param([string]$Editor)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot/Resolve-Editor.ps1" -Editor $Editor
$mono = Join-Path $Editor 'Data/MonoBleedingEdge'
$runner = Join-Path $mono 'bin/mono.exe'
$folder = Join-Path $PSScriptRoot '../Game/Assets/Kitchen'
$logs = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot '../Game/Logs')
$binary = Join-Path $logs.FullName 'PracticeTests.exe'
& $runner "$mono/lib/mono/4.5/mcs.exe" -langversion:7.2 -warnaserror "-out:$binary" `
    "$folder/Runtime/CookingPan.cs" "$folder/Runtime/PracticeSession.cs" "$folder/Runtime/StoveSounds.cs" "$folder/Runtime/TwoPanSession.cs" `
    "$PSScriptRoot/Tests/PracticeTests.cs"
if ($LASTEXITCODE) { throw 'Practice compilation failed.' }
& $runner $binary "$folder/Resources/Voice"
if ($LASTEXITCODE) { throw 'Practice tests failed.' }
