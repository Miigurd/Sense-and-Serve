# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build)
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
    $launch += '-supplyTrial'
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
    Wait-Probes 'score=0 .*beef=8'
    Send-Ticket 3 atShelf 1300
    foreach ($left in 7..0) {
        Send-Ticket 2 shelf 650
        Wait-Probes "beef=$left .*Deaf=BeefStrips"
        Send-Ticket 3 discard 550
        Wait-Probes "beef=$left .*Deaf=-"
    }
    Send-Probe 3 expire
    Wait-Probes 'phase=Results.*beef=0'
    Send-Probe 3 next
    Wait-Probes 'shift=2 phase=Serving.*score=0 .*beef=0' @(1,2,3) 25
    'PASS eight withdrawals exhausted the crate and it stayed empty overnight'
    Send-Ticket 3 'guest:Beef Tapa' 1300
    Send-Ticket 1 take
    Wait-Probes '#1 .*Beef Tapa' @(1)
    Send-Ticket 3 atShelf 1300
    Send-Ticket 2 shelf 550
    Wait-Probes 'beef=0 supply=\[Empty' @(2)
    Start-Sleep -Seconds 5
    Wait-Probes 'score=0 .*beef=0 .*Deaf=-'
    Send-Ticket 3 atShop 1300
    Send-Ticket 2 buy 600
    Wait-Probes 'score=0 .*supply=\[Restock costs .*Not enough' @(2)
    Wait-Probes 'score=0 .*beef=0 .*Deaf=-'
    'PASS matching order grants no free portion and no purchase without funds'
    Send-Ticket 3 fund
    Send-Ticket 2 buy
    Wait-Probes 'score=0 .*Deaf=Restock Box'
    Send-Ticket 3 atShelf 1400
    Send-Ticket 2 shelf
    Wait-Probes 'score=0 .*beef=8 .*Deaf=-'
    Send-Ticket 2 shelf
    Wait-Probes 'score=0 .*beef=7 .*Deaf=BeefStrips'
    Send-Ticket 3 fund
    Send-Ticket 3 atShop 1300
    Send-Ticket 2 buy 650
    Wait-Probes 'score=20 .*supply=\[Free your hands' @(2)
    Wait-Probes 'score=20 .*beef=7 .*Deaf=BeefStrips'
    'PASS one $20 box refilled eight and occupied hands prevented a second charge'
    Send-Probe 3 expire
    Wait-Probes 'phase=Results'
    Send-Probe 3 next
    Wait-Probes 'shift=3 phase=Serving.*score=20 .*beef=7 .*Deaf=-' @(1,2,3) 25
    'PASS unused stock and cash carried over to day three'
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
