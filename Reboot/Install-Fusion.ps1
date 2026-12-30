# Run with Unity closed. Supply the original Photon download.
param([string]$Package = "$HOME/Downloads/Photon-Fusion-2.1.2-Stable-2279.unitypackage")
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path "$PSScriptRoot/../Game").Path
if (Test-Path "$game/Library/EditorInstance.json") { throw 'Close the Game editor first.' }
if ((Get-FileHash -LiteralPath $Package).Hash -ne '852E95D2E080A7C76F8376E5BC054CB5153267140687C4FD66B9E1CA242AEA66') {
    throw 'Expected the original Fusion 2.1.2 stable build 2279 package.'
}
$stage = New-Item -ItemType Directory -Force "$game/Library/FusionInstall-2279"
tar -xf $Package -C $stage.FullName
if ($LASTEXITCODE) { throw 'Package extraction failed.' }
$assets = Get-ChildItem -LiteralPath $stage.FullName -Recurse -Filter pathname
foreach ($entry in $assets) {
    $path = (Get-Content -LiteralPath $entry.FullName -Raw).Trim()
    if ($path -notmatch '^Assets/Photon/(Fusion|PhotonRealtime|PhotonLibs)/' -or $path.Contains('..')) { continue }
    $dest = Join-Path $game $path
    $src = $entry.Directory.FullName
    if (Test-Path -LiteralPath "$src/asset") {
        New-Item -Type Directory -Force -Path (Split-Path $dest) | Out-Null
        Copy-Item -LiteralPath "$src/asset" -Destination $dest -Force
    } else {
        New-Item -Type Directory -Force -Path $dest | Out-Null
    }
    Copy-Item -LiteralPath "$src/asset.meta" -Destination "$dest.meta" -Force
}
if (!(Test-Path "$game/Assets/Photon/Fusion/Assemblies/Fusion.Runtime.dll")) { throw 'Missing Fusion runtime.' }
Write-Output 'Installed Fusion 2.1.2 build 2279 without sample projects. Configure your local Fusion App ID in Unity.'
