# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build, [switch]$LunchFirst)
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
    $launch += '-eventTrial'
    # Remote peers deliberately request the opposite sequence. Only the host may choose.
    if (($i -eq 3) -eq [bool]$LunchFirst) { $launch += '-lunchFirst' }
    else { $launch += '-dishFirst' }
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

function Test-AdvancePrep([bool]$special) {
    # Stage one advance portion. Discard simulates its removal for cooking.
    # Only supply the plated fixture when the held-back portion has a buyer.
    $left = if ($special) { 6 } else { 7 }
    Send-Ticket 3 atShelf 1400
    Send-Ticket 2 shelf
    Wait-Probes "beef=$left .*Deaf=BeefStrips"
    Send-Ticket 3 discard
    Wait-Probes "beef=$left .*Deaf=-"
    Send-Ticket 3 sample 1400
    Send-Ticket 1 take
    if (!$special) {
        Wait-Probes '#1 .*Lumpia' @(1)
        Wait-Probes 'score=0 .*beef=7 '
        'PASS normal guest retained Lumpia and advance beef went unsold'
        return
    }
    Wait-Probes '#2 .*Beef Tapa' @(1)
    foreach ($peer in 2,3) {
        if ((Read-Probe $peer) -match '#2 [^\]]*Beef Tapa') { throw 'Special revealed a private ticket' }
    }
    Send-Ticket 3 'send:2:Designate:Beef Tapa'
    Send-Ticket 3 'cook:Beef Tapa' 1300
    Wait-Probes 'Deaf=Plated Beef Tapa.*positions=.*Deaf\([^)]*, 5\.6' @(2,3) 15
    Send-Ticket 2 pass
    Wait-Probes 'pass=Beef Tapa'
    Send-Ticket 3 collect 1200
    Wait-Probes 'positions=.*Blind\([^)]*, 3\.4' @(1,3) 15
    Send-Ticket 1 pass
    Wait-Probes 'routes=0/2 pass=-'
    Wait-Probes '#2 .*WaitingForFood' @(1,2,3) 25
    Send-Ticket 3 approach:2 1250
    # The remote avatar may be pushed toward the table center by its collider.
    # Wait for both peers to reach the row of dining tables, then require the actual sale.
    Wait-Probes 'positions=.*Blind\([^,]*, [^,]*, -[23]\.' @(1,3) 25
    Start-Sleep -Milliseconds 650
    Send-Ticket 1 twice:2
    Wait-Probes 'score=40 .*open=0 .*beef=6 '
    'PASS featured draw, private slip and one $40 payment for the advance portion'
}

try {
    # Manager hosts. Waiter and Chef join from independent batch players.
    Start-Probe 3 host
    Wait-Probes 'Lobby.*owners=0' @(3) 75
    Start-Probe 1 join3
    Start-Probe 2 join3
    Wait-Probes 'Lobby.*owners=0' @(1,2,3) 75
    Send-Probe 1 Blind
    Send-Probe 2 Deaf
    Send-Probe 3 Mute
    Wait-Probes 'ready=True.*avatars=3' @(1,2,3) 30
    Send-Probe 3 start
    Wait-Probes 'phase=Serving.*pass=-' @(1,2,3) 60
    Wait-Probes 'today=Normal tomorrow=Normal eventDay=1'
    'PASS normal day one'
    Test-AdvancePrep $false
    $sequence = @('FeaturedDish','Lunch')
    if ($LunchFirst) { $sequence = @('Lunch','FeaturedDish') }
    $current = 'Normal'
    foreach ($day in 2..3) {
        $kind = $sequence[$day-2]
        Send-Probe 3 expire
        Wait-Probes "phase=Results.*today=$current tomorrow=$kind eventDay=$day .*shown=True"
        $dish = [regex]::Match((Read-Probe 3),'dish=\[([^\]]*)\]').Groups[1].Value
        if (($kind -eq 'FeaturedDish') -ne ($dish.Length -gt 0)) { throw 'Wrong dish data' }
        $label = [regex]::Escape("dish=[$dish]")
        Send-Probe 2 next
        Start-Sleep -Milliseconds 1000
        Wait-Probes "phase=Results.*tomorrow=$kind eventDay=$day $label shown=True"
        Send-Probe 3 next
        Wait-Probes "shift=$day phase=Serving.*today=$kind tomorrow=Normal eventDay=$day $label shown=True" @(1,2,3) 25
        "PASS day $day host selection, results, authority and reminder on all peers ($kind $dish)"
        if ($kind -eq 'FeaturedDish') {
            Wait-Probes 'dish=\[Beef Tapa\] shown=True portions=7 beef=7'
            Test-AdvancePrep $true
        }
        $current = $kind
    }
    Send-Probe 3 expire
    Wait-Probes 'shift=3 phase=Results.*tomorrow=Normal eventDay=0'
    'PASS final results clear forecast'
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
$report = Get-Content "$root/client3.log" | Where-Object { $_ -match '^\[Demand\]' }
if (!($report -match 'event=Normal .*standard=1 featured=0 .*sold=0 base=0 taken=1 soldUnits=0 unsoldUnits=1') -or
    !($report -match 'event=FeaturedDish .*standard=1 featured=1 .*sold=1 base=40 taken=1 soldUnits=1 unsoldUnits=0')) {
    throw "Incorrect demand report $report"
}
'PASS host accounting and clean exits'
