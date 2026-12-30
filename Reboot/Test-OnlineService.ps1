# Requires a Windows build, internet access and three Photon connections.
param([switch]$Resilience)
$ErrorActionPreference='Stop'
$game=(Resolve-Path "$PSScriptRoot/../Game").Path
$folder="$game/Builds/Practice"
$run=[guid]::NewGuid().ToString('N')
$players=New-Object System.Collections.ArrayList
$code=''
$clocks=@{}
try {
    foreach ($seat in 'Cook','Prep','Finish') {
        $log="$game/Logs/Shift-$run-$seat.log"
        $flags='-crewLobby -checkShift {0} {1} -batchmode -nographics -logFile "{2}"' -f $seat,$code,$log
        if ($Resilience) { $flags+=' -resilience' }
        $proc=Start-Process -FilePath "$folder/OnePan.exe" -WorkingDirectory $folder -WindowStyle Hidden -ArgumentList $flags -PassThru
        [void]$players.Add(@{Process=$proc;Seat=$seat;Log=$log})
        if ($seat -eq 'Cook') {
            $until=[DateTime]::UtcNow.AddSeconds(60)
            do {
                Start-Sleep -Milliseconds 300
                if ((Test-Path $log) -and (Get-Content $log -Raw) -match 'SHIFT ROOM ([1-6][0-9]{7})') { $code=$Matches[1] }
                if ($proc.HasExited -or [DateTime]::UtcNow -gt $until) { throw "Room creation failed. See $log" }
            } until ($code)
        }
    }
    $deadline=[DateTime]::UtcNow.AddMinutes(9)
    while (@($players | Where-Object { !$_.Process.HasExited }).Count) {
        foreach ($job in $players) {
            if (!(Test-Path $job.Log)) { continue }
            $lines=Get-Content $job.Log -Raw
            # Photon logs handled admission failures while retrying a closed room.
            if ($job.Seat -ne 'Cook' -and $lines -match 'PASS online plate 16 ') {
                $lines=$lines -replace 'StartGameException: ShutdownReason: GameNotFound,', 'Closed room'
                $lines=$lines -replace 'Photon\.Realtime\.OperationException: [^\r\n]+\(ErrorCode: 32758\)', 'Closed room'
            }
            if ($lines -match 'Exception:|Lobby cleanup:|Room startup:|missing script|NullReference') {
                throw "Shift failure. See $($job.Log)"
            }
        }
        if ([DateTime]::UtcNow -gt $deadline) { throw "Shift timeout $run" }
        Start-Sleep -Milliseconds 500
    }
    foreach ($job in $players) {
        $log=Get-Content -LiteralPath $job.Log -Raw
        if ($job.Process.ExitCode -ne 0 -or !$log.Contains("PASS online service $($job.Seat)") -or
            ($job.Seat -eq 'Cook' -and !$log.Contains('PASS shared pause and resume')) -or
            ($job.Seat -eq 'Finish' -and (!$log.Contains('PASS direct tray exchange') -or !$log.Contains('PASS shared bay 0') -or !$log.Contains('PASS shared bay 1')))) { throw "Service failed. See $($job.Log)" }
        if ($job.Seat -eq 'Cook' -and !$log.Contains('PASS host left during paid shift')) { throw 'Host exit failed' }
        if ($job.Seat -ne 'Cook' -and !$log.Contains('PASS host exit and confirmed receipt')) { throw 'Host loss failed' }
        if ($Resilience) {
            foreach ($round in 4,5) {
                if ($job.Seat -eq 'Cook') {
                    if ($log -notmatch "PASS recovery clock $round ([0-9.]+)") { throw "Missing hold $round" }
                    $clocks[$round]=$Matches[1]
                } elseif (!$log.Contains("PASS held view $round "+$clocks[$round])) { throw "Clock mismatch $round $($job.Log)" }
            }
            if ($job.Seat -ne 'Cook' -and !$log.Contains("PASS restored tray via relay $($job.Seat)")) { throw 'Recovery failed' }
        }
        foreach ($n in 1..16) {
            if ([regex]::Matches($log,"PASS online plate $n score 100 PHP 140").Count -ne 1) { throw "Payment mismatch $n $($job.Log)" }
        }
        Write-Output "PASS $($job.Seat) 16 plates, PHP 2240 across fixtures"
    }
    Write-Output "PASS three Fusion players $run"
} finally {
    foreach ($job in $players) {
        if (!$job.Process.HasExited) { $job.Process.Kill(); $job.Process.WaitForExit() }
    }
}
