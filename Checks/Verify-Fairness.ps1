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
    $launch += '-maintenanceTrial'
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
    Wait-Probes '^Level2 .*current=Normal .*paid=0 .*rev=0 '
    1..3 | ForEach-Object { Send-Ticket 3 fund }
    Wait-Probes 'score=60 '
    Send-Probe 3 expire
    Wait-Probes 'phase=Results.*next=SupplierDelay'
    Send-Probe 3 next
    Wait-Probes 'shift=2 phase=Serving.*score=60 .*current=SupplierDelay .*cue=Briefing' @(1,2,3) 30
    Send-Ticket 3 bothShop 1700
    foreach ($slot in 1,2) { Send-Probe $slot ticket:shopPress }
    Wait-Probes 'panel=\[\[SPACE\] BUY \$20 / Collect in 10s\]' @(1,2)
    Start-Sleep -Milliseconds 750
    Wait-Probes 'panel=\[\[SPACE\] BUY' @(1,2)
    foreach ($slot in 1,2) { Send-Probe $slot ticket:shopPress }
    Wait-Probes 'score=40 .*paid=20 wait=[1-9].*rev=1 .*cue=Paid .*boxes=0'
    Start-Sleep -Milliseconds 850
    $buyer = @(1,2 | Where-Object { (Read-Probe $_) -match 'feedback=\[Paid /' })
    if ($buyer.Count -ne 1) { Show-Probes; throw 'Expected one confirmed buyer' }
    $collector = 3 - $buyer[0]
    $role = if ($collector -eq 1) { 'Blind' } else { 'Deaf' }
    "PASS both panels persisted and only slot $buyer paid"
    Wait-Probes 'score=40 .*paid=20 wait=0 .*cue=Ready .*boxes=0' @(1,2,3) 30
    Send-Ticket $collector shopPress 900
    Wait-Probes 'panel=\[\[SPACE\] COLLECT PAID BOX\]' @($collector)
    Send-Ticket $collector shopPress
    Wait-Probes "score=40 .*paid=0 .*rev=2 .*boxes=1 .*$role=Restock Box"
    Send-Ticket $buyer[0] oldShop 1500
    Wait-Probes 'score=40 .*paid=0 .*rev=2 .*boxes=1'
    "PASS slot $collector collected and an obsolete pickup could not buy another box"
    Send-Ticket $buyer[0] shopPress
    Send-Ticket $buyer[0] shopPress
    Wait-Probes 'score=20 .*paid=20 .*rev=3 .*cue=Paid'
    Send-Probe 1 leave
    Wait-Probes 'MainMenu runners=0' @(1) 60
    # The two remaining players keep their roles in the lobby.
    Wait-Probes 'Lobby.*owners=2 ready=False local=Deaf avatars=2' @(2) 60
    Wait-Probes 'Lobby.*owners=2 ready=False local=Mute avatars=2' @(3) 60
    Send-Probe 1 join3
    Wait-Probes 'Lobby.*owners=2 ready=False' @(1,2,3) 60
    Send-Probe 1 Blind
    Wait-Probes 'ready=True.*avatars=3' @(1,2,3) 30
    Send-Probe 3 start
    Wait-Probes '^Level2 .*shift=1 phase=Serving.*score=0 .*current=Normal next=Normal down=False fixed=False paid=0 wait=0 rev=0 .*cue=Silent panel=\[\] boxes=0 feedback=\[\]' @(1,2,3) 60
    'PASS departure during delivery, rejoin, reclaim and clean restart'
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
