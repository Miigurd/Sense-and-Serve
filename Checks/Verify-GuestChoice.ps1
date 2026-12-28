# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build, [switch]$Forced, [switch]$DuringSpecial)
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
    if ($DuringSpecial) { $launch += @('-eventTrial','-dishFirst') }
    if ($Forced) { $launch += @('-forcedChanges','-choiceTrial') }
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
    if ($DuringSpecial) {
        Send-Probe 3 expire
        Wait-Probes 'phase=Results.*tomorrow=FeaturedDish'
        Send-Probe 3 next
        Wait-Probes 'shift=2 phase=Serving.*today=FeaturedDish .*shown=True' @(1,2,3) 25
    }
    Send-Ticket 3 guest:Lumpia 1300
    Send-Ticket 1 take
    Send-Ticket 2 send:1:Designate:Lumpia
    Send-Ticket 3 cook:Lumpia 1200
    Send-Ticket 3 pass
    Wait-Probes 'routes=1/0 pass=Lumpia'
    Send-Ticket 3 'offer:Beef Tapa' 1300
    Send-Ticket 1 take
    Wait-Probes '#2 .*Beef Tapa' @(1)
    Send-Ticket 2 'send:2:Designate:Beef Tapa' 600
    if ($Forced) {
        Wait-Probes '#2 .*WaitingForFood' @(1,2,3) 28
        if ((Read-Probe 2) -match 'offer2=|bonus2=') { throw 'Unexpected choice in baseline' }
        Wait-Probes 'Changed: Lumpia' @(1) 27
        Wait-Probes 'routes=1/0 pass=Lumpia.*Changed;v3;' @(2,3)
        'PASS forced half-patience change kept the existing plate'
    } else {
        Wait-Probes 'offer2=Lumpia' @(2)
        Wait-Probes 'offer2=pending' @(1)
        Send-Ticket 3 send:2:AcceptChange 550
        Send-Ticket 3 send:2:Next 600
        Send-Ticket 3 send:2:Late 550
        Wait-Probes 'offer2=Lumpia.*Beef Tapa / Late' @(2)
        Send-Ticket 2 save:2 450
        Send-Ticket 2 send:2:AcceptChange
        Wait-Probes 'bonus2=20.*Changed: Lumpia' @(1)
        Wait-Probes 'bonus2=20.*Changed;v3;' @(2,3)
        Send-Ticket 2 replay:2 850
        Wait-Probes 'score=0 .*routes=1/0 pass=Lumpia.*Changed;v3;' @(2,3)
        "PASS remote Manager choice, Chef rejection and delay signal, private revision, stale dispatch refused"
        Send-Ticket 1 send:2:Call:Lumpia
        Send-Ticket 2 send:2:Designate:Lumpia
        Send-Ticket 2 send:2:RoutePass
        Wait-Probes 'routes=2/0 pass=Lumpia'
        Send-Ticket 3 collect 1200
        Send-Ticket 1 pass
        Wait-Probes 'routes=0/2 pass=-'
        Send-Ticket 2 send:1:RouteHands
        Wait-Probes 'routes=0/1 pass=-'
        Send-Ticket 2 send:2:RouteHands
        Wait-Probes 'routes=0/2 pass=-'
        Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 30
        Send-Ticket 3 approach:2 1200
        Send-Ticket 1 twice:2
        Wait-Probes 'score=35 .*open=1'
        'PASS redirected pass and held dish, exactly one $15 sale and $20 tip'
        Send-Ticket 3 offer:Tocino 1200
        Send-Ticket 1 take
        Wait-Probes 'offer3=' @(2)
        Send-Ticket 2 send:3:KeepOrder
        Wait-Probes '#3 .*Tocino;v1' @(1)
        if((Read-Probe 2) -match 'offer3=|bonus3='){throw 'Keep failed'}
        Send-Ticket 3 cook:Tocino 1200
        Send-Ticket 3 pass
        Send-Ticket 3 collect 1200
        Send-Ticket 1 pass
        Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 25
        Send-Ticket 3 approach:3 1200
        Send-Ticket 1 table:3
        Wait-Probes 'score=60 .*open=1'
        "PASS explicit keep paid base price only"
        Send-Ticket 3 'offer:Beef Tapa' 1300
        Send-Ticket 1 take
        Wait-Probes 'offer4=' @(2)
        Send-Ticket 3 'cook:Beef Tapa' 1600
        Wait-Probes '#4 .*Beef Tapa;v1' @(1)
        if ((Read-Probe 2) -match 'offer4=|bonus4='){throw 'Proposal survived plating'}
        Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 25
        Send-Ticket 3 age:4
        Wait-Probes 'score=60 .*open=1'
        "PASS plating closes offer, no timeout penalty"
    }
    Send-Probe 3 expire
    Wait-Probes 'phase=Results'
    Send-Probe 3 next
    $nextDay = if ($DuringSpecial) { 3 } else { 2 }
    Wait-Probes "shift=$nextDay phase=Serving.*open=0"
    "PASS clean next day"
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
