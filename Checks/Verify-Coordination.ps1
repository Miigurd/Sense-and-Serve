# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build, [switch]$Late)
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
    $launch += '-faultFirst'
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
    Wait-Probes '^Level3 .*party=None'
    foreach ($day in 2..3) {
        Send-Probe 3 expire
        Wait-Probes 'phase=Results'
        Send-Probe 3 next
        Wait-Probes "shift=$day phase=Serving" @(1,2,3) 30
    }
    Wait-Probes 'party=Expected pairCount=0 .*15s'
    Send-Ticket 3 admit:Lumpia:standard 1500
    Send-Ticket 1 take
    Wait-Probes 'party=Together pairCount=1 .*#1 .*Pair / Lumpia' @(1)
    Send-Ticket 1 send:1:Call:Lumpia
    Send-Ticket 3 send:1:Designate:Lumpia
    Send-Ticket 2 send:1:Next
    Wait-Probes '#1 .*Pair / Lumpia / Next' @(2)
    Wait-Probes '#1 .*Pair / Lumpia > Lumpia / Next' @(3)
    Send-Ticket 3 'admit:Beef Tapa:standard' 1500
    Send-Ticket 1 take
    Wait-Probes 'party=Together pairCount=2 .*#2 .*Pair / Beef Tapa' @(1)
    Wait-Probes '#2 .*Pair / Awaiting mark' @(2,3)
    Send-Ticket 3 send:2:Repeat
    Wait-Probes '#2 .*Repeat!' @(1)
    Send-Ticket 1 'send:2:Call:Beef Tapa'
    Send-Ticket 3 'send:2:Designate:Beef Tapa'
    Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 35
    'PASS private tickets, relay, repeat, mark and Chef acknowledgement'
    # Stage the second plate while the Waiter carries the first.
    Send-Ticket 3 cook:Lumpia 1400
    Send-Ticket 2 pass
    Wait-Probes 'routes=1/0 pass=Lumpia'
    Send-Ticket 3 collect 1400
    Send-Ticket 1 pass
    Wait-Probes 'routes=0/1 pass=-'
    Send-Ticket 3 'cook:Beef Tapa' 1400
    Send-Ticket 2 pass
    Wait-Probes 'routes=2/1 pass=Beef Tapa'
    Send-Ticket 3 approach:1 1600
    Send-Ticket 1 twice:1 400
    Wait-Probes 'score=15 .*party=FirstPaid .*First paid'
    'PASS first plate pays immediately despite duplicate delivery'
    if ($Late) { Wait-Probes 'score=15 .*party=Missed .*tip missed' @(1,2,3) 24 }
    Send-Ticket 3 collect 1400
    Send-Ticket 1 pass
    Wait-Probes 'routes=0/2 pass=-'
    Send-Ticket 3 approach:2 1500
    Send-Ticket 1 twice:2
    $total = if ($Late) { 55 } else { 75 }
    $outcome = if ($Late) { 'Missed' } else { 'Tipped' }
    Wait-Probes "score=$total .*open=0 .*party=$outcome"
    Send-Probe 3 expire
    Wait-Probes "phase=Results.*score=$total .*party=$outcome"
    "PASS pair $outcome total $total on all peers"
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
