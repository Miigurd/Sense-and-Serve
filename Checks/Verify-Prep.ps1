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
    Wait-Probes 'prep=None buffer=False .*plan=False'
    Send-Probe 3 expire
    Wait-Probes 'phase=Results.*prep=None .*count=8 plan=True .*shown=True'
    $supply = [regex]::Escape([regex]::Match((Read-Probe 3),'supply=\[[^\]]+\]').Value)
    if (!$supply) { throw 'No named ingredient' }
    Send-Probe 1 portion
    Send-Probe 2 buffer
    Start-Sleep -Milliseconds 1200
    Wait-Probes "prep=None .*$supply count=8"
    Send-Probe 3 portion
    Wait-Probes "prep=Portion .*$supply count=8"
    Send-Probe 3 portion
    Wait-Probes 'prep=None .*count=8'
    Send-Probe 3 buffer
    Wait-Probes 'prep=BurnBuffer .*count=8'
    Send-Probe 3 portion
    Wait-Probes 'prep=Portion .*count=8'
    'PASS host-only selection, undo and switch on all peers'
    Send-Probe 3 next
    Wait-Probes "shift=2 phase=Serving .*prep=None buffer=False $supply count=9 plan=False" @(1,2,3) 30
    Send-Probe 3 next
    Send-Probe 3 buffer
    Start-Sleep -Milliseconds 1200
    Wait-Probes "shift=2 .*prep=None buffer=False $supply count=9 plan=False"
    if (!$LunchFirst) {
        Wait-Probes 'dish=\[Beef Tapa\] shown=True portions=8 beef=9'
        Send-Probe 3 ticket:atShelf
        Start-Sleep -Milliseconds 1800
        Send-Probe 2 ticket:shelf
        Wait-Probes 'count=8 .*beef=8 .*Deaf=BeefStrips'
        Send-Probe 2 ticket:shelf
        Wait-Probes 'count=9 .*beef=9 .*Deaf=-'
        'PASS remote Chef takes and returns temporary portion'
    }
    'PASS one extra portion despite repeated start'
    Send-Probe 3 expire
    Wait-Probes 'phase=Results.*prep=None .*count=8 plan=True .*shown=True'
    Wait-Probes 'beef=8 '
    Send-Probe 3 buffer
    Wait-Probes 'prep=BurnBuffer .*count=8 plan=True'
    Send-Probe 3 next
    Wait-Probes 'shift=3 phase=Serving .*prep=None buffer=True .*count=8 plan=False' @(1,2,3) 30
    Send-Probe 3 expire
    Wait-Probes 'phase=Results.*prep=None buffer=False .*count=-1 plan=False .*tomorrow=Normal'
    'PASS single-day buffer and no final offer'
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
'PASS clean exits'
