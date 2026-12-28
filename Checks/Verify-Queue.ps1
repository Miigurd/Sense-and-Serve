# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build, [switch]$Lunch, [switch]$LunchOnDayThree)
if ($LunchOnDayThree) { $Lunch = $true }
$day = if ($LunchOnDayThree) { 3 } elseif ($Lunch) { 2 } else { 1 }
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
    $launch = @('-batchmode','-nographics','-noaudio',
                '-logFile',"client$i.log",'-crewProbe',$i,'-job-worker-count','1')
    if ($Lunch) {
        $launch += '-lunchTrial'
        $launch += if ($LunchOnDayThree) { '-dishFirst' } else { '-lunchFirst' }
    }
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
    Start-Sleep -Seconds 5
    Send-Probe 3 start
    Wait-Probes 'phase=Serving.*doors=open' @(1,2,3) 75
    if ($Lunch) {
        Send-Probe 3 expire
        Wait-Probes 'shift=1 phase=Results'
        Send-Probe 3 next
        if ($LunchOnDayThree) {
            Wait-Probes 'shift=2 phase=Serving.*lunch=normal' @(1,2,3) 25
            Send-Probe 3 expire
            Wait-Probes 'shift=2 phase=Results'
            Send-Probe 3 next
        }
        Wait-Probes "shift=$day phase=Serving.*lunch=before" @(1,2,3) 25
    }
    Wait-Probes 'queue=2 front=[1-9]\d* open=0 .*line=\d+/\d+' @(1,2,3) 40
    $pair = [regex]::Match((Read-Probe 3),'line=(\d+)/(\d+)')
    $first = $pair.Groups[1].Value
    $second = $pair.Groups[2].Value
    Wait-Probes "front=$first open=0 .*line=$first/$second"
    "PASS unattended window accumulated $first/$second on all peers"
    Send-Probe 1 window
    Wait-Probes 'front=0 open=1'
    Wait-Probes "front=$second open=1" @(1,2,3) 20
    "PASS next guest advanced in order"
    if (!$Lunch) {
        Send-Probe 1 window
        Start-Sleep -Milliseconds 1200
        Wait-Probes "front=$second open=1 hold=True"
        Wait-Probes "front=$second open=0 hold=False left=0" @(1,2,3) 95
        'PASS guided first call held the line and recovered after a missed order'
        Send-Probe 1 window
        Wait-Probes 'front=0 open=1'
        Wait-Probes 'front=[1-9]\d* open=1 hold=False' @(1,2,3) 20
    }
    Send-Probe 1 window
    Wait-Probes 'front=0 open=2'
    Wait-Probes 'front=[1-9]\d* open=2 hold=True' @(1,2,3) 30
    Send-Probe 1 window
    Start-Sleep -Seconds 1
    Wait-Probes 'front=[1-9]\d* open=2 hold=True'
    "PASS third order blocked"
    Wait-Probes 'queue=4 front=[1-9]' @(1,2,3) 42
    "PASS full line during rush"
    if ($Lunch) {
        Wait-Probes 'queue=4 .*open=2 hold=True .*lunch=rush short=[1-3]' @(1,2,3) 12
        Wait-Probes 'queue=4 .*open=2 hold=True .*lunch=quiet' @(1,2,3) 23
        'PASS four counter places and two occupied tickets through lunch'
    }
    Wait-Probes 'left=[1-9]' @(1,2,3) 38
    if ($Lunch) {
        Wait-Probes 'lunch=after' @(1,2,3) 30
        # A remaining guest is not evidence of a fresh arrival.
        $slot = if ($LunchOnDayThree) { 9 } else { 8 }
        $deadline = (Get-Date).AddSeconds(18)
        do {
            $resumed = Select-String -Quiet -Path "$root/client3.log" -Pattern "\[Rhythm\] day=$day t=10[0-5]\.\d+ attempts=$slot slot=$slot pending=0"
            if ((Get-Date) -gt $deadline) { throw 'No new admission after lunch' }
            Start-Sleep -Milliseconds 250
        } until ($resumed)
        Wait-Probes 'queue=[1-4] .*lunch=after' @(1,2,3) 10
        'PASS customers returned after quiet interval'
    }
    "PASS walkout replicated"
    Send-Probe 3 expire
    Wait-Probes 'phase=Results'
    if ($day -lt 3) {
        Send-Probe 3 next
        $next = $day + 1
        Wait-Probes "shift=$next phase=Serving.*doors=open queue=0 front=0 open=0 hold=False left=0" @(1,2,3) 20
        'PASS next day reopened'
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
