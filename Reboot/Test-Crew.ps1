param([string]$Editor,[switch]$UnityAssembly)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot/Resolve-Editor.ps1" -Editor $Editor
$mono = Join-Path $Editor 'Data/MonoBleedingEdge'
$runner = Join-Path $mono 'bin/mono.exe'
$game = (Resolve-Path "$PSScriptRoot/../Game").Path
$folder = "$game/Assets/Kitchen"
$logs = New-Item -ItemType Directory -Force -Path "$game/Logs"
$binary = "$game/Logs/CrewTests.exe"
$inputs = @("$folder/Runtime/CookingPan.cs","$folder/Runtime/PlateSession.cs","$folder/Runtime/ServiceShift.cs","$folder/Runtime/CrewRules.cs")
if ($UnityAssembly) {
    Copy-Item "$game/Library/ScriptAssemblies/Kitchen.Runtime.dll" $logs.FullName -Force
    $inputs = @("-r:$game/Logs/Kitchen.Runtime.dll","-r:$mono/lib/mono/4.5/Facades/netstandard.dll")
}
& $runner "$mono/lib/mono/4.5/mcs.exe" -langversion:7.2 -warnaserror "-out:$binary" @inputs "$PSScriptRoot/Tests/CrewTests.cs"
if ($LASTEXITCODE) { throw 'Crew compilation failed.' }
& $runner $binary "$folder/Resources/Voice"
if ($LASTEXITCODE) { throw 'Crew tests failed.' }
