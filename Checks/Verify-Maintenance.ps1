# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build, [switch]$FaultFirst)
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
    $launch += '-maintenanceTrial'
    if ($FaultFirst) { $launch += '-faultFirst' }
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
        if ($s -match '^Level[23] ') { "$i " + ($s -replace ' stock=.*? pass=', ' pass=') }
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
    $scene = if ($FaultFirst) { 'Level3' } else { 'Level2' }
    Wait-Probes "^$scene .*current=Normal next=Normal down=False .*paid=0"
    Send-Ticket 3 fund
    Send-Ticket 3 fund
    Wait-Probes 'score=40 '
    $money = 40
    $order = @('SupplierDelay','HobFault')
    if ($FaultFirst) { $order = @('HobFault','SupplierDelay') }
    foreach ($day in 2..3) {
        $eventName = $order[$day-2]
        Send-Probe 3 expire
        Wait-Probes "phase=Results.*next=$eventName"
        Send-Probe 3 next
        Wait-Probes "shift=$day phase=Serving.*score=$money .*current=$eventName next=Normal" @(1,2,3) 25
        if ($eventName -eq 'SupplierDelay') {
            $delay = if ($day -eq 2) { 10 } else { 15 }
            Wait-Probes "down=False .*paid=0 .*prompt=.*Collect in ${delay}s"
            Send-Ticket 3 atShop 1500
            Wait-Probes 'positions=.*Deaf\([^,]+, [^,]+, 6\.' @(2,3)
            Send-Ticket 2 buy 550
            $money -= 20
            Wait-Probes "score=$money .*paid=20 wait=[1-9].*Deaf=-"
            Send-Ticket 2 buy 550
            Wait-Probes 'feedback=\[Already paid' @(2)
            Wait-Probes "score=$money .*paid=20 wait=0 .*COLLECT PAID BOX.*cue=Ready .*Deaf=-" @(1,2,3) 30
            Send-Ticket 2 buy
            Wait-Probes "score=$money .*paid=0 .*Deaf=Restock Box"
            Send-Ticket 2 buy 650
            Wait-Probes 'feedback=\[Free your hands' @(2)
            Wait-Probes "score=$money .*paid=0 .*Deaf=Restock Box"
            "PASS day $day delivery ETA, repeat order, collection and full hands"
        } else {
            Wait-Probes 'down=True fixed=False paid=0 .*Instant.*cue=Pressure'
            Send-Ticket 3 atHob 1600
            Wait-Probes 'positions=.*Deaf\(-[45]\.' @(2,3)
            Send-Ticket 2 repair 400
            Wait-Probes 'feedback=\[Space again' @(2)
            Wait-Probes "score=$money .*down=True fixed=False"
            Send-Ticket 2 repair 500
            $money -= 15
            Wait-Probes "score=$money .*down=False fixed=True .*cue=Ready"
            Send-Ticket 2 repair
            Wait-Probes "score=$money .*down=False fixed=True .*cue=Silent"
            "PASS day $day confirmation and single repair cost"
        }
    }
    Send-Probe 3 expire
    Wait-Probes "phase=Results.*score=5 .*next=Normal .*paid=0"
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
