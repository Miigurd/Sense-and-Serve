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
    Send-Probe 3 relight
    Wait-Probes 'lamp=1/FF3838/True' @(2)
    Send-Probe 3 relight
    Wait-Probes 'lamp=2/FF3838/True' @(2)
    Wait-Probes 'lamp=2/FF3838/False' @(2,3)
    "PASS remote Chef received repeated Manager lights and reset"
    Send-Ticket 3 priority:WindowFirst
    Wait-Probes 'priority=-1 '
    Send-Ticket 3 priority:PassFirst
    Wait-Probes 'priority=-2 '
    Send-Ticket 1 priority:WindowFirst
    Wait-Probes 'priority=-2 '
    "PASS Manager controls landmarks before seating"
    Show-Probes
    Send-Ticket 3 guest:Lumpia 1500
    Send-Ticket 2 take
    if((Read-Probe 3) -match '\[#'){throw 'Chef accepted window'}
    Send-Ticket 1 take 300
    Wait-Probes '#1 .*Lumpia' @(1)
    Wait-Probes '#1 .*Awaiting mark' @(2,3)
    if(((Read-Probe 2)+(Read-Probe 3)) -match 'Lumpia'){throw 'leak'}
    "PASS private first request"
    Send-Ticket 1 send:1:Call:Lumpia 200
    Wait-Probes 'Lumpia >' @(3)
    Send-Ticket 3 send:1:Designate:Tocino 180
    Wait-Probes '#1 .*Tocino;v2;Ordering' @(2)
    Wait-Probes 'lamp=3/FF6699/' @(2)
    "PASS pre-seat post and coral light"
    Send-Ticket 3 guest:Tocino 1100
    Send-Ticket 1 take 300
    Wait-Probes '#2 .*Tocino' @(1)
    Send-Ticket 2 send:1:Next
    Wait-Probes 'Tocino / Next' @(3)
    Send-Ticket 3 send:1:Designate:Lumpia
    Wait-Probes 'Lumpia;v3' @(2)
    Wait-Probes 'lamp=4/FFC726/' @(2)
    Send-Ticket 2 stale:1
    Send-Ticket 2 send:1:Designate:Tocino
    if((Read-Probe 3) -notmatch 'Lumpia;v3'){throw 'stale reply or unauthorized change'}
    "PASS wrong mark corrected, stale reply and non-manager rejected"
    Send-Ticket 3 send:2:Repeat
    Wait-Probes 'Repeat!' @(1)
    Send-Ticket 1 send:2:Call:Tocino
    Wait-Probes 'Tocino >' @(3)
    Send-Ticket 3 send:2:Designate:Tocino
    Wait-Probes '#2 .*Tocino;v2;' @(2)
    Send-Ticket 2 send:2:Out
    Wait-Probes 'Tocino / Out' @(3)
    Send-Ticket 3 change:2:Lumpia
    Wait-Probes 'Changed: Lumpia' @(1)
    Wait-Probes 'Changed;v3' @(2,3)
    Send-Ticket 3 change:2:Tocino
    Wait-Probes 'Changed: Tocino' @(1)
    Send-Ticket 1 send:2:Call:Tocino
    Send-Ticket 3 send:2:Designate:Tocino
    Send-Ticket 3 send:2:Priority
    Send-Ticket 2 send:1:Next
    Wait-Probes 'Lumpia / Next.*! Tocino' @(2)
    Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 35
    Show-Probes
    "PASS two active seats, repeat, changed requests and Chef replies"
    if ((Read-Probe 3) -notmatch '#1  (T[0-9]+) ') { throw 'No first seat' }
    $firstSeat = $Matches[1]
    Send-Ticket 3 save:1

    Send-Ticket 3 cook:Lumpia 1150
    Send-Ticket 2 pass
    Wait-Probes 'pass=Lumpia'
    Send-Ticket 3 collect 1100
    Send-Ticket 1 pass
    Wait-Probes 'Blind=[^-].*pass=-'
    Send-Ticket 3 cook:Tocino 1100
    Send-Ticket 2 pass
    Wait-Probes 'Blind=[^-].*pass=Tocino'
    "PASS simultaneous dishes"
    Send-Ticket 3 approach:2 1100
    Send-Ticket 1 table:2
    Wait-Probes 'score=0 .*#2 .*WaitingForFood;plate'
    "PASS wrong table kept food"
    Send-Ticket 1 table:2
    Wait-Probes 'Blind=[^-].*#2 .*WaitingForFood;-'
    Send-Ticket 3 approach:1 1100
    Send-Ticket 1 twice:1
    Wait-Probes 'score=15 .*pass=Tocino.*#2 '
    Send-Ticket 3 collect 1100
    Send-Ticket 1 pass
    Wait-Probes 'Blind=[^-].*pass=-'
    Send-Ticket 3 approach:2 1100
    Send-Ticket 1 table:2
    Wait-Probes 'score=40 .*pass=-$'
    Show-Probes
    "PASS two payouts"

    Start-Sleep -Seconds 17
    Send-Ticket 3 guest:Lumpia 1400
    Send-Ticket 1 take
    Wait-Probes '#3 .*Awaiting mark;v1;' @(2,3)
    Wait-Probes '#3 .*WaitingForFood' @(1,2,3) 38
    Send-Ticket 3 replay:3
    Wait-Probes '#3 .*Awaiting mark;v1;' @(2,3)
    Wait-Probes '#3 .*Lumpia' @(1)
    Send-Ticket 3 send:3:Repeat
    Wait-Probes '#3 .*Lumpia.*Repeat!' @(1)
    Wait-Probes '#3 .*Awaiting mark' @(3)
    Send-Ticket 1 send:3:Call:Lumpia
    Wait-Probes '#3 .*Lumpia > Awaiting mark' @(3)
    "PASS private recall after seating, manual repeat and stale guest rejection"
    Show-Probes
    Send-Ticket 3 cook:Lumpia 1100
    Send-Ticket 2 pass
    Wait-Probes 'pass=Lumpia'
    Send-Ticket 3 collect 1100
    Send-Ticket 1 pass
    Wait-Probes 'Blind=[^-].*pass=-'
    if ((Read-Probe 3) -notmatch "#3  $firstSeat  Lumpia > Awaiting mark;v1;") { throw 'Expected a clean reused seat' }
    Send-Ticket 3 save:3
    Send-Ticket 3 approach:3 1100
    Send-Probe 1 deadline
    Start-Sleep -Milliseconds 650
    Send-Ticket 3 close 200
    Wait-Probes 'phase=Results.*score=40 ' @(1,2,3) 20
    Show-Probes
    $sent=Select-String -Path "$root/Checks/1/events" -Pattern 'Delivery sent to DiningTable_.* with 0\.[0-9]*[1-9][0-9]*s remaining'
    if(!$sent -or !(Select-String -Path "$root/client3.log" -SimpleMatch '[Tickets] Late table interaction reached closed host')) {throw 'No confirmed late packet'}
    $sent.Line
    "PASS host rejected late delivery"
    Send-Probe 3 next
    Wait-Probes 'shift=2 phase=Serving.*score=40 .*pass=-$' @(1,2,3) 20
    "PASS day reset"
    Send-Ticket 3 guest:Lumpia 1400
    Send-Ticket 1 take
    Wait-Probes '#4 .*Lumpia' @(1)
    Send-Ticket 3 replay:4
    Wait-Probes '#4 .*Awaiting mark;v1;' @(2,3)
    Send-Ticket 3 send:4:Designate:Lumpia
    Send-Ticket 3 guest:Lumpia 1400
    Send-Ticket 1 take
    Wait-Probes '#5 .*Lumpia' @(1)
    Send-Ticket 3 send:5:Designate:Lumpia
    Send-Ticket 2 send:4:Next
    Wait-Probes '#4 .*Lumpia / Next' @(3)
    Send-Ticket 3 cook:Lumpia 1100
    Send-Ticket 2 pass
    Wait-Probes 'routes=4/0 pass=Lumpia'
    Send-Ticket 3 collect 1100
    Send-Ticket 1 pass
    Wait-Probes 'routes=0/4 pass=-'
    Send-Ticket 3 cook:Lumpia 1100
    Send-Ticket 2 pass
    Wait-Probes 'routes=5/4 pass=Lumpia'
    Send-Ticket 2 send:4:RoutePass
    Wait-Probes 'routes=5/4 pass=Lumpia'
    Send-Ticket 3 send:4:RoutePass
    Wait-Probes 'routes=4/5 pass=Lumpia'
    Send-Ticket 3 send:4:Designate:Tocino
    Wait-Probes 'routes=0/5 pass=Lumpia'
    Send-Ticket 3 send:4:Designate:Lumpia
    Wait-Probes 'routes=4/5 pass=Lumpia'
    Send-Ticket 3 send:4:RouteHands
    Wait-Probes 'routes=5/4 pass=Lumpia'
    "PASS separate identical plates, corrections and both redirects"
    Wait-Probes 'WaitingForFood.*WaitingForFood' @(1,2,3) 35
    Send-Ticket 3 send:4:Designate
    Wait-Probes 'routes=5/0 pass=Lumpia'
    Send-Ticket 3 approach:4 1100
    Send-Ticket 1 twice:4
    Wait-Probes 'score=55 .*routes=5/0 pass=Lumpia.*#5 '
    "PASS unmarked delivery paid once"
    Send-Ticket 3 collect 1100
    Send-Probe 1 ticket:pass
    Send-Probe 2 ticket:pass
    Start-Sleep -Seconds 2
    Wait-Probes 'pass=-'
    foreach ($slot in 1..3) {
        if ([regex]::Matches((Read-Probe $slot),'(Blind|Deaf)=Plated Lumpia').Count -ne 1) {
            throw 'Expected a single owner after competing pickups'
        }
    }
    if ((Read-Probe 3) -match 'Deaf=Plated Lumpia') {
        Send-Ticket 2 pass
        Wait-Probes 'pass=Lumpia'
        Send-Ticket 1 pass
    }
    Wait-Probes 'Blind=Plated Lumpia.*routes=0/5'
    Send-Ticket 3 approach:5 1100
    Send-Ticket 1 table:5
    Wait-Probes 'score=70 .*pass=-$'
    "PASS single-owner pickup and both second-day payouts"
    Send-Ticket 3 guest:Tocino 1400
    Send-Ticket 1 take
    Wait-Probes '#6 .*Tocino' @(1)
    Send-Ticket 3 save:6
    Send-Probe 2 leave
    Wait-Probes 'Lobby.*owners=2' @(1,3) 65
    Wait-Probes 'MainMenu runners=0' @(2) 40
    Send-Probe 2 join3
    Wait-Probes 'Lobby.*owners=2' @(2) 55
    Send-Probe 2 Deaf
    Wait-Probes 'ready=True.*avatars=3' @(1,2,3) 40
    Send-Probe 3 start
    Wait-Probes 'phase=Serving.*pass=-' @(1,2,3) 60
    Send-Ticket 3 guest:Tocino 1400
    Send-Ticket 1 take
    Wait-Probes '#1 .*Tocino' @(1)
    Send-Ticket 3 replay:1
    Wait-Probes 'score=0 .*priority=0 routes=0/0 pass=-.*#1 .*Awaiting mark;v1;' @(2,3)
    "PASS departed teammate, replacement and stale dispatch rejection"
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
