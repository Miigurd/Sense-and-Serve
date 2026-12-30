# Start three isolated Windows players on loopback. No non-local connections.
$ErrorActionPreference='Stop'
$game=(Resolve-Path "$PSScriptRoot/../Game").Path
$folder="$game/Builds/Practice"
$token=[guid]::NewGuid().ToString('N')
$code=Get-Random -Minimum 100000 -Maximum 1000000
$jobs=@()
try {
    foreach ($seat in 'Cook','Prep','Finish') {
        $log="$game/Logs/Crew-$token-$seat.log"
        $flags='-crew {0} 127.0.0.1 {1} -crewCheck -screen-fullscreen 0 -screen-width 640 -screen-height 400 -logFile "{2}"' -f $seat,$code,$log
        # Standalone players on one PC otherwise compete for the same DirectX cache at shutdown.
        $cache=New-Item -ItemType Directory -Force -Path "$game/Logs/CrewTemp/$seat"
        $oldTemp=$env:TEMP
        $oldTmp=$env:TMP
        try {
            $env:TEMP=$cache.FullName
            $env:TMP=$cache.FullName
            $proc=Start-Process -FilePath "$folder/OnePan.exe" -WorkingDirectory $folder -ArgumentList $flags -WindowStyle Hidden -PassThru
        } finally {
            $env:TEMP=$oldTemp
            $env:TMP=$oldTmp
        }
        $jobs+=@{Seat=$seat; Log=$log; Process=$proc}
        if ($seat -eq 'Cook') { Start-Sleep -Seconds 2 }
    }
    $deadline=[DateTime]::UtcNow.AddSeconds(110)
    while (@($jobs | Where-Object { !$_.Process.HasExited }).Count -gt 0) {
        foreach ($job in $jobs) {
            if ((Test-Path $job.Log) -and (Select-String -Path $job.Log -Pattern 'Exception:|Crew check timeout|NullReference|missing script')) {
                throw "Player failure. See $($job.Log)"
            }
        }
        if ([DateTime]::UtcNow -gt $deadline) { throw "Crew test timeout $token" }
        Start-Sleep -Milliseconds 500
    }
    $payout=$null
    foreach ($job in $jobs) {
        $log=Get-Content $job.Log -Raw
        $role=if ($job.Seat -eq 'Cook') {'host'} else {$job.Seat}
        if ($job.Process.ExitCode -ne 0 -or $log -notmatch 'Input System module state changed to: Shutdown' -or
            $log -notmatch "PASS crew $role paid ([0-9]+)") { throw "Incomplete check $($job.Log)" }
        if ($payout -and $payout -ne $Matches[1]) { throw 'Payout disagreement' }
        $payout=$Matches[1]
        if ($log -notmatch 'PASS live stations') { throw "Movement check missed for $role" }
        if ($role -eq 'Prep' -and $log -notmatch 'PASS carried input') { throw 'No physical input' }
        if ($role -eq 'Finish' -and $log -notmatch 'PASS carried output reconnect') { throw 'Missing reconnect with cooked tray' }
        if ($log -match 'Error when writing PSO|Exception:') { throw "Unexpected player error in $($job.Log)" }
        if ($role -eq 'host' -and $log -notmatch 'PASS crew restart') { throw 'Restart missed' }
        if ($role -ne 'host' -and $log -notmatch 'PASS clean seat') { throw 'Stale station' }
        if ($role -eq 'host' -and $log -notmatch 'PASS crew reconnect') { throw 'Reconnect missed' }
        if ($role -eq 'Finish' -and $log -notmatch 'Crew kitchen cue FlipDue') { throw 'Missing pan audio' }
        Write-Output "PASS $role PHP $payout"
    }
    Write-Output "PASS three local players $token"
} finally {
    foreach ($job in $jobs) {
        if (!$job.Process.HasExited) { $job.Process.Kill(); $job.Process.WaitForExit() }
    }
}
