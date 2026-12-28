# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build, [switch]$Legacy)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot "../LocalArchive~/CrewBuild/$Build"
if (!(Test-Path "$root/Kitchen.exe") -or (Test-Path "$root/Checks")) {
    throw 'Use a fresh multiplayer check build so previous state cannot satisfy a test.'
}
$players = @{}

function Send-Probe([int]$i, [string]$action) {
    $dir = "$root/Checks/$i"
    [IO.Directory]::CreateDirectory($dir) | Out-Null
    $limit = (Get-Date).AddSeconds(8)
    while (Test-Path "$dir/command") {
        if ((Get-Date) -gt $limit) { throw "Unconsumed command in slot $i" }
        Start-Sleep -Milliseconds 120
    }
    [IO.File]::WriteAllText("$dir/next", $action)
    [IO.File]::Move("$dir/next", "$dir/command")
}

function Start-Probe([int]$i, [string]$action) {
    Send-Probe $i $action
    $launch = @('-crewTickets','-crewLatency','-batchmode','-nographics','-noaudio',
                '-logFile',"client$i.log",'-crewProbe',$i,'-job-worker-count','1')
    if ($Legacy) { $launch += '-legacyVIP' }
    else { $launch += @('-eventTrial','-dishFirst') }
    $players[$i] = Start-Process -FilePath "$root/Kitchen.exe" -WorkingDirectory $root -WindowStyle Hidden -ArgumentList $launch -PassThru
}

function Read-Probe([int]$i) {
    $file = "$root/Checks/$i/state"
    if (!(Test-Path $file)) { return '' }
    # Don't block a player publishing a snapshot while we read.
    try {
        $stream = [IO.File]::Open($file, 'Open', 'Read', 'ReadWrite, Delete')
        $reader = [IO.StreamReader]::new($stream)
        try { return $reader.ReadToEnd() } finally { $reader.Dispose() }
    } catch [IO.IOException] { return '' }
}

function Show-Probes {
    foreach ($i in 1..3) {
        $s = Read-Probe $i
        if ($s -match '^Level1 ') { "$i " + ($s -replace ' stock=.*? pass=', ' pass=') }
    }
}

function Wait-Probes([string]$pattern, [int[]]$slots = @(1,2,3), [int]$seconds = 12) {
    $limit = (Get-Date).AddSeconds($seconds)
    do {
        $ok = $true
        foreach ($i in $slots) {
            if ((Read-Probe $i) -notmatch $pattern) { $ok = $false }
        }
        if ($ok) { return }
        Start-Sleep -Milliseconds 160
    } while ((Get-Date) -lt $limit)
    Show-Probes
    throw "Timed out waiting for $pattern on slots $slots"
}

function Send-Ticket([int]$i, [string]$action, [int]$ms = 980) {
    Send-Probe $i "ticket:$action"
    Start-Sleep -Milliseconds $ms
}

try {
    # Chef hosts. Waiter and Manager join from independent batch players.
    Start-Probe 3 host
    Wait-Probes 'Lobby.*owners=0' @(3) 75
    Start-Probe 1 join3
    Start-Probe 2 join3
    Wait-Probes 'Lobby.*owners=0' @(1,2,3) 75
    Send-Probe 1 Blind
    Send-Probe 2 Mute
    Send-Probe 3 Deaf
    Wait-Probes 'ready=True.*avatars=3' @(1,2,3) 30
    Send-Probe 3 start
    Wait-Probes 'phase=Serving.*pass=-' @(1,2,3) 60
    # Keep the delivered recipe and timing fixed across both rulesets.
    # Day one draws a VIP, day two draws Standard, day three misses the tip.
    $total = 0
    foreach ($day in 1..3) {
        $n = 3*$day
        $first = $n-2
        $second = $n-1
        $draw = if ($day -eq 2) { 'standard' } else { 'vip' }
        $start = if ($Legacy) { 'Disabled' } else { 'Expected' }
        Wait-Probes "shift=$day phase=Serving.*booking=$start" @(1,2,3) 25
        if (!$Legacy) {
            $kind = @('Normal','FeaturedDish','Lunch')[$day-1]
            Wait-Probes "today=$kind .*shown=True .*notice=3rd guest reserved"
        }
        Send-Ticket 3 admit:Lumpia:standard 1250
        Send-Ticket 1 take
        Wait-Probes "#$first .*Lumpia" @(1)
        Send-Ticket 3 admit:Tocino:standard 1250
        Send-Ticket 1 take
        Wait-Probes "#$second .*Tocino" @(1)
        Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 32
        Send-Ticket 3 "age:$first"
        Send-Ticket 3 "age:$second"
        Wait-Probes 'open=0'
        Send-Ticket 3 "admit:Beef Tapa:$draw" 1300
        if (!$Legacy) { Wait-Probes 'booking=Active notice=Reserved guest' }
        Send-Ticket 1 take
        Wait-Probes "#$n .*Beef Tapa" @(1)
        if (!$Legacy) {
            Wait-Probes "Reservation #$n .*30s seated"
            # The announced special may have the same name as the private order.
            $views = ((Read-Probe 2)+(Read-Probe 3)) -replace 'dish=\[Beef Tapa\]', ''
            if ($views -match 'Beef Tapa') {throw 'Private order leaked'}
        }
        Send-Ticket 2 "send:${n}:Designate:Beef Tapa"
        Send-Ticket 3 'cook:Beef Tapa' 1300
        Send-Ticket 3 pass
        Wait-Probes 'pass=Beef Tapa'
        Send-Ticket 3 collect 1200
        Send-Ticket 1 pass
        Wait-Probes "routes=0/$n pass=-"
        Wait-Probes "#$n .*WaitingForFood" @(1,2,3) 25
        if (!$Legacy) { Wait-Probes "Reservation #$n .*Serve in" }
        if ($day -eq 3) {
            Send-Ticket 3 "late:$n"
            if (!$Legacy) { Wait-Probes 'Tip expired, base pay remains' }
        }
        Send-Ticket 3 "approach:$n" 1250
        Send-Ticket 1 "twice:$n"
        $pay = if ($Legacy) { if ($draw -eq 'vip') {120} else {40} } elseif ($day -eq 3) {40} else {60}
        $total += $pay
        $state = if ($Legacy) {'Disabled'} elseif ($day -eq 3) {'BaseOnly'} else {'Tipped'}
        Wait-Probes "score=$total .*open=0 .*booking=$state"
        "PASS day $day draw=$draw pay=$pay total=$total result=$state duplicate delivery rejected"
        if ($day -lt 3) {
            Send-Probe 3 expire
            Wait-Probes 'phase=Results'
            Send-Probe 3 next
        }
    }
    Send-Probe 3 leave
    Wait-Probes 'MainMenu runners=0' @(1,2,3) 60
} finally {
    foreach ($i in $players.Keys) {
        if (!$players[$i].HasExited) { Send-Probe $i quit }
    }
    foreach ($p in $players.Values) {
        if (!$p.WaitForExit(20000)) { Write-Warning "Player $($p.Id) still running" }
    }
}
foreach ($i in 1..3) {
    if (Select-String -Path "$root/client$i.log","$root/Checks/$i/events" -Pattern 'Exception:|Assertion failed|Probe error') {
        throw "Inspect local logs for slot $i"
    }
}
'PASS all three players exited cleanly'
