# Starts one short-lived, closed, unlisted host using the local Fusion settings.
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path "$PSScriptRoot/../Game").Path
$folder = "$game/Builds/Practice"
$log = "$game/Logs/Fusion-$([guid]::NewGuid().ToString('N')).log"
$flags = '-checkFusionHost -batchmode -nographics -logFile "{0}"' -f $log
$player = Start-Process -FilePath "$folder/OnePan.exe" -WorkingDirectory $folder -ArgumentList $flags -WindowStyle Hidden -PassThru
try {
    if (!$player.WaitForExit(90000)) { throw "Host timed out. See $log" }
    $output = Get-Content -LiteralPath $log -Raw
    if ($player.ExitCode -ne 0 -or $output -match 'Exception:|Fusion host startup failed|Fusion check failed|Fusion shutdown failed') {
        throw "Fusion player check failed. See $log"
    }
    foreach ($marker in 'PASS Fusion settings','PASS closed unlisted Fusion cloud host, three seats','PASS Fusion shutdown') {
        if (!$output.Contains($marker)) { throw "Missing $marker in $log" }
        Write-Output $marker
    }
} finally {
    if (!$player.HasExited) { $player.Kill(); $player.WaitForExit() }
}
