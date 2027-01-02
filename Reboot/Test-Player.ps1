param([switch]$Build, [switch]$Batch, [switch]$Automation, [ValidateRange(1,10)][int]$Runs=1)
$ErrorActionPreference = 'Stop'
if ($Automation -and $Batch) { throw 'UI Automation requires a Windows player window.' }
if ($Automation) {
    Add-Type -AssemblyName UIAutomationClient
    # Process.MainWindowHandle skips hidden windows. Limit lookup to the test player's threads.
    if (!('Kitchen.PracticeWindow' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
namespace Kitchen {
    public static class PracticeWindow {
        delegate bool Callback(IntPtr handle, IntPtr arg);
        [DllImport("user32.dll")]
        static extern bool EnumThreadWindows(int id, Callback callback, IntPtr arg);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr handle, StringBuilder text, int size);
        public static IntPtr Find(Process player) {
            var found = IntPtr.Zero;
            var text = new StringBuilder(128);
            foreach (ProcessThread thread in player.Threads) {
                EnumThreadWindows(thread.Id, (handle, arg) => {
                    if (GetClassName(handle, text, text.Capacity) > 0 && text.ToString() == "UnityWndClass")
                        found = handle;
                    return found == IntPtr.Zero;
                }, IntPtr.Zero);
                if (found != IntPtr.Zero) break;
            }
            return found;
        }
    }
}
'@
    }
}
$game = (Resolve-Path (Join-Path $PSScriptRoot '../Game')).Path
if ($Build) {
    $token = [guid]::NewGuid().ToString('N')
    $request = Join-Path $game 'Library/BuildPractice.request'
    $result = Join-Path $game 'Library/BuildPractice.result'
    if (!(Test-Path "$game/Library/EditorInstance.json")) { throw 'Open Game in Unity Hub first' }
    if (Test-Path $request) { throw 'A build is already pending' }
    Set-Content $request -Value $token -NoNewline -Encoding ascii
    $end = [DateTime]::UtcNow.AddMinutes(5)
    do {
        Start-Sleep -Seconds 1
        $reply = Get-Content $result -Raw -ErrorAction SilentlyContinue
    } until ($reply -like "$token *" -or [DateTime]::UtcNow -ge $end)
    if ($reply -ne "$token PASS") { throw "Build failed or timed out. $token $reply" }
    Write-Output "PASS Windows build $token"
}
function Test-OnePanProcess {
param([string]$game, [switch]$Batch, [switch]$Automation)
$player = Join-Path $game 'Builds/Practice/OnePan.exe'
$log = Join-Path $game "Logs/OnePan-$([guid]::NewGuid()).log"
Write-Output "Player check log $log"
$arguments = '-practiceCheck -screen-fullscreen 0 -logFile "{0}"' -f $log
if ($Batch) { $arguments = "-batchmode " + $arguments }
$process = Start-Process -FilePath $player -WorkingDirectory (Split-Path $player) -ArgumentList $arguments -WindowStyle Hidden -PassThru
# Keep the native handle open until the Unity player has returned its exit code.
$handle = $process.Handle
$queried = $false
if ($Automation) {
    # Exercise the Windows accessibility provider after the practice scene starts.
    # Query only this test window. No simulated input or screen reader setting changes.
    $deadline = [DateTime]::UtcNow.AddSeconds(45)
    while (!$process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        $process.Refresh()
        if ((Test-Path $log) -and
            (Select-String -LiteralPath $log -SimpleMatch 'Checking one-pan player' -Quiet)) {
            $hwnd = [Kitchen.PracticeWindow]::Find($process)
            if ($hwnd -eq [IntPtr]::Zero) { Start-Sleep -Milliseconds 150; continue }
            $window = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
            if ($window.Current.ProcessId -eq $process.Id) {
                $null = $window.FindAll([System.Windows.Automation.TreeScope]::Children,
                    [System.Windows.Automation.Condition]::TrueCondition)
                $queried = $true
                Write-Output 'PASS Windows UI Automation window query'
                break
            }
        }
        Start-Sleep -Milliseconds 150
    }
}
if (!$process.WaitForExit(90000)) {
    if (!$process.HasExited) { $process.Kill() }
    throw "Player check timed out. See $log"
}
$process.WaitForExit()
Write-Output "Windows player exit code [$($process.ExitCode)]"
if ($process.ExitCode -ne 0) { throw "Player exited with code $($process.ExitCode). See $log" }
if ($Automation -and !$queried) { throw "UI Automation never reached the practice window. See $log" }
$output = Get-Content -LiteralPath $log -Raw
$version = (Get-Content "$game/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[-1]
if (!$output.Contains("Initialize engine version: $version ")) { throw "Expected Unity $version in $log" }
if (!$output.Contains('Input System module state changed to: Shutdown.')) { throw "Incomplete Unity shutdown. See $log" }
if ($output -notmatch 'PASS stove previews' -or $output -notmatch 'PASS one-pan player' -or
    $output -notmatch 'PASS two-pan player' -or
    $output -notmatch 'PASS complete plate player' -or
    $output -notmatch 'PASS full service player' -or
    $output -notmatch 'PASS reference station' -or
    $output -notmatch 'PASS ticket interface' -or
    $output -notmatch 'PASS local lobby' -or
    $output -notmatch 'PASS simultaneous mono bells and resumed call' -or
    $output -notmatch 'PASS manual teammate warnings' -or
    $output -match 'Exception:|Cannot get data|Error loading|NullReference|missing script') {
    throw "Player verification failed. See $log"
}
Write-Output 'PASS Windows practice player'
}

for ($run=1; $run -le $Runs; $run++) {
    Write-Output "Starting player check $run of $Runs"
    Test-OnePanProcess -game $game -Batch:$Batch -Automation:$Automation
}
