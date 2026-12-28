# Run with a fresh Windows multiplayer check build. This connects three players to Photon.
param([Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}$')][string]$Build,
    [ValidateSet('Steady','Waves','Deferred','FinalRoute')][string]$Trial='FinalRoute')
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
    $launch = @('-crewBaseline','-batchmode','-nographics','-noaudio',
                '-logFile',"client$i.log",'-crewProbe',$i,'-job-worker-count','1')
    if ($Trial -ne 'FinalRoute') { $launch += '-rhythmTrial' }
    if ($Trial -eq 'Steady') { $launch += '-steadyArrivals' }
    if ($Trial -in 'Steady','Waves') { $launch += '-skipBlocked' }
    if ($Trial -eq 'FinalRoute') { $launch += '-probeLastCall' }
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
    "PASS $Trial started on three clients"
    Wait-Probes 'doors=last' @(1,2,3) 195
    "PASS last call replicated"
    Wait-Probes 'doors=closed' @(1,2,3) 20
    "PASS admission cutoff replicated"
    Wait-Probes 'phase=Results' @(1,2,3) 65
    $scores = @(1..3 | ForEach-Object {[regex]::Match((Read-Probe $_),'score=(\d+)').Groups[1].Value} | Sort-Object -Unique)
    if($scores.Count -ne 1 -or !$scores[0]){throw 'Score disagreement'}
    $lines = @(Select-String -LiteralPath "$root/client3.log" -SimpleMatch '[Rhythm]' | ForEach-Object {$_.Line})
    $lines
    if(!($lines -match 'closed day=1')){throw 'Missing close summary'}
    $admit=@($lines -match 'slot=[1-9] ')
    if($admit.Count -gt 9 -or ($lines -match ' t=1[5-8]\d\.\d+ .*slot=[1-9] ')){throw 'Late or excess guest'}
    $trace=Get-Content "$root/Checks/3/trace.tsv"
    $payments=@($trace | Where-Object {$_ -match '^1\s+[\d.]+\s+state\s+\d+ /'} |
        ForEach-Object {($_ -split '\s+')[3]} | Select-Object -Unique)
    "PASS results score=$scores paid=$($payments.Count-1) admitted=$($admit.Count)"
    if($Trial -eq 'FinalRoute'){
        if(!($lines -match 't=149\.\d+ .*slot=9 ') -or $payments.Count -ne 10){throw 'Final route was not completed'}
        'PASS deferred ninth guest paid before close'
    }
    Send-Probe 3 next
    Wait-Probes 'shift=2 phase=Serving.*doors=open' @(1,2,3) 20
    'PASS next day reopened'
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
