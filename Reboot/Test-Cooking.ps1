param(
    [string]$Editor,
    [switch]$UnityAssembly
)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot/Resolve-Editor.ps1" -Editor $Editor
$mono = Join-Path $Editor 'Data/MonoBleedingEdge'
$runner = Join-Path $mono 'bin/mono.exe'
$source = Join-Path $PSScriptRoot '../Game/Assets/Kitchen/Runtime/CookingPan.cs'
$suite = Join-Path $PSScriptRoot 'Tests/CookingPanTests.cs'
$logs = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot '../Game/Logs')
$binary = Join-Path $logs.FullName 'CookingPanTests.exe'
$inputs = @($source, $suite)
if ($UnityAssembly) {
    $runtime = Get-Item (Join-Path $PSScriptRoot '../Game/Library/ScriptAssemblies/Kitchen.Runtime.dll')
    if ($runtime.LastWriteTimeUtc -lt (Get-Item $source).LastWriteTimeUtc) { throw 'Refresh Game in Unity before testing.' }
    $binary = Join-Path $logs.FullName 'UnityCookingPanTests.exe'
    $copy = Join-Path $logs.FullName 'Kitchen.Runtime.dll'
    Copy-Item -LiteralPath $runtime.FullName -Destination $copy -Force
    $inputs = @("-r:$copy", "-r:$mono/lib/mono/4.5/Facades/netstandard.dll", $suite)
}
& $runner "$mono/lib/mono/4.5/mcs.exe" -langversion:7.2 -warnaserror "-out:$binary" @inputs
if ($LASTEXITCODE) { throw 'Cooking test compilation failed.' }
& $runner $binary
if ($LASTEXITCODE) { throw 'Cooking tests failed.' }
