param([string]$Editor)
$ErrorActionPreference = 'Stop'
$line = Get-Content (Join-Path $PSScriptRoot '../Game/ProjectSettings/ProjectVersion.txt') -First 1
if ($line -notmatch '^m_EditorVersion: (6000\.3\.\d+f\d+)$') { throw "Unexpected Unity version: $line" }
$version = $Matches[1]
if (!$Editor) { $Editor = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor" }
if (!(Test-Path -LiteralPath (Join-Path $Editor 'Unity.exe'))) { throw "Install Unity $version or pass -Editor." }
return $Editor
