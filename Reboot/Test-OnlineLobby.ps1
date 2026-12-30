# Requires a built Windows player and internet. Runs a private, temporary room.
$ErrorActionPreference='Stop'
$game=(Resolve-Path "$PSScriptRoot/../Game").Path
$folder="$game/Builds/Practice"
$signals=New-Item -ItemType Directory -Force "$game/Builds/Logs"
$players=New-Object System.Collections.ArrayList
function Start-LobbySeat([string]$Seat,[string]$Code='') {
    $token=[guid]::NewGuid().ToString('N')
    $log="$game/Logs/Online-$Seat-$token.log"
    $flags='-crewLobby -checkOnline {0} {1} {2} -batchmode -nographics -logFile "{3}"' -f $Seat,$token,$Code,$log
    $proc=Start-Process -FilePath "$folder/OnePan.exe" -WorkingDirectory $folder -WindowStyle Hidden -ArgumentList $flags -PassThru
    $job=@{Process=$proc; Seat=$Seat; Log=$log; Stop="$signals/$token.leave"}
    [void]$players.Add($job)
    return $job
}
function Wait-LobbyEvent($Job,[string]$Pattern) {
    $end=[DateTime]::UtcNow.AddSeconds(65)
    do {
        if (Test-Path $Job.Log) {
            $output=Get-Content -LiteralPath $Job.Log -Raw
            if ($output -match $Pattern) { return $Matches[0] }
        }
        if ($Job.Process.HasExited) { break }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $end)
    throw "Missing $Pattern in $($Job.Log)"
}
function Stop-LobbySeat($Job) {
    if (!$Job.Process.HasExited) { Set-Content -LiteralPath $Job.Stop -Value 'leave' }
    if (!$Job.Process.WaitForExit(55000) -or $Job.Process.ExitCode -ne 0) { throw "Player failed: $($Job.Log)" }
    $output=Get-Content -LiteralPath $Job.Log -Raw
    # Photon logs a handled StartGameException on expected admission refusals.
    $output=$output -replace 'StartGameException: ShutdownReason: (ConnectionRefused|GameIsFull|GameClosed|GameNotFound|OperationCanceled),', 'Handled admission result'
    if ($output -match 'ROOM REJECTED Room full|ROOM REJECTED Room not found') {
        $output=$output -replace 'Photon\.Realtime\.OperationException: [^\r\n]+\(ErrorCode: (32765|32758|32764)\)', 'Handled room result'
    }
    if ($Job.Seat -eq 'Cancel' -and $output -match 'ShutdownReason: OperationCanceled') {
        $output=$output -replace 'System\.OperationCanceledException: Operation canceled', 'Handled cancellation'
    }
    if ($output -notmatch 'PASS lobby return' -or $output -match 'Exception:|Lobby reset failed|Lobby cleanup:|Room startup:') {
        throw "Unexpected lobby exit: $($Job.Log)"
    }
}
try {
    $cook=Start-LobbySeat Cook
    $created=Wait-LobbyEvent $cook 'ROOM 1[0-9]{7} Cook MASK 1'
    $code=$created.Split(' ')[1]
    Write-Output 'PASS unlisted Cook room and region'
    $prep=Start-LobbySeat Prep $code
    foreach ($job in $cook,$prep) { $null=Wait-LobbyEvent $job 'MASK 3' }
    Write-Output 'PASS Prep joined by code'
    $duplicate=Start-LobbySeat Prep $code
    $null=Wait-LobbyEvent $duplicate 'ROOM REJECTED Seat unavailable'
    Stop-LobbySeat $duplicate
    Write-Output 'PASS duplicate seat refused'
    $finish=Start-LobbySeat Finish $code
    foreach ($job in $cook,$prep,$finish) { $null=Wait-LobbyEvent $job 'MASK 7' }
    Write-Output 'PASS all players agree on ready roster'
    $extra=Start-LobbySeat Finish $code
    $null=Wait-LobbyEvent $extra 'ROOM REJECTED Room full'
    Stop-LobbySeat $extra
    Write-Output 'PASS capacity'
    Stop-LobbySeat $prep
    foreach ($job in $cook,$finish) { $null=Wait-LobbyEvent $job 'MASK 5' }
    $again=Start-LobbySeat Prep $code
    $null=Wait-LobbyEvent $again 'MASK 7'
    Write-Output 'PASS departure and seat reuse'
    Stop-LobbySeat $cook
    foreach ($job in $again,$finish) {
        $null=Wait-LobbyEvent $job 'ROOM REJECTED Room disconnected'
        Stop-LobbySeat $job
    }
    Write-Output 'PASS host departure and guest lobby return'
    $wrong=Start-LobbySeat Prep $code
    $null=Wait-LobbyEvent $wrong 'ROOM REJECTED Room not found'
    Stop-LobbySeat $wrong
    Write-Output 'PASS expired code refused without creating a room'
    $cancel=Start-LobbySeat Cancel $code
    Stop-LobbySeat $cancel
    Write-Output 'PASS cancellation and return to LAN'
} finally {
    foreach ($job in $players) {
        if (!$job.Process.HasExited) { Set-Content -LiteralPath $job.Stop -Value 'leave' }
    }
    foreach ($job in $players) {
        if (!$job.Process.WaitForExit(15000)) { $job.Process.Kill(); $job.Process.WaitForExit() }
    }
}
