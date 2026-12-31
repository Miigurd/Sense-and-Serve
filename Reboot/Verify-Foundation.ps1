param(
    [string]$Editor,
    [switch]$OpenUnity,
    [switch]$RunningEditor
)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot/Resolve-Editor.ps1" -Editor $Editor
$project = (Resolve-Path (Join-Path $PSScriptRoot '../Game')).Path
Push-Location $project
try {
    $version = Get-Content ProjectSettings/ProjectVersion.txt -First 1
    if ($RunningEditor) {
        $current = Get-Content Library/EditorInstance.json -Raw | ConvertFrom-Json
        if ($version -ne "m_EditorVersion: $($current.version)") { throw 'Wrong Unity editor is open.' }
    }
    $packages = (Get-Content Packages/manifest.json -Raw | ConvertFrom-Json).dependencies
    foreach ($name in $packages.PSObject.Properties.Name) {
        if ($name -notlike 'com.unity.modules.*' -and $name -notin 'com.unity.ugui','com.unity.nuget.mono-cecil','com.photonengine.voice-fusion') { throw "Unexpected dependency: $name" }
    }
    if (!$packages.'com.unity.modules.audio') { throw 'Missing audio' }
    $locked = (Get-Content Packages/packages-lock.json -Raw | ConvertFrom-Json).dependencies
    $voiceHash='1b93daae7984009cedc51f761a198d145fcf44ad'
    if ($packages.'com.photonengine.voice-fusion' -ne "https://github.com/Photon-Server/Photon-UPM.git#$voiceHash") { throw "Unexpected Voice SDK" }
    foreach ($entry in $locked.PSObject.Properties) {
        if ($entry.Name -eq 'com.photonengine.voice-fusion' -and $entry.Value.source -eq 'git' -and $entry.Value.hash -eq $voiceHash) { continue }
        if ($entry.Name -eq 'com.unity.nuget.mono-cecil' -and $entry.Value.source -eq 'registry' -and $entry.Value.url -eq 'https://packages.unity.com' -and $entry.Value.version -eq '1.11.6') { continue }
        if ($entry.Value.source -ne 'builtin') { throw "Non-builtin package: $($entry.Name)" }
    }
    foreach ($name in $packages.PSObject.Properties.Name) {
        if ($locked.$name.version -ne $packages.$name) { throw "Unresolved module $name" }
    }
    if ($packages.'com.unity.ugui' -ne '2.0.0' -or $packages.'com.unity.nuget.mono-cecil' -ne '1.11.6') { throw 'Missing Fusion dependencies' }
    if (!(Test-Path Assets/Photon/Fusion/Assemblies/Fusion.Runtime.dll)) { throw 'Run Reboot/Install-Fusion.ps1 before opening Unity.' }
    $guids = @{}
    foreach ($item in Get-ChildItem Assets -Recurse -Force) {
        if ($item.Extension -eq '.meta') { continue }
        $meta = Get-Content -LiteralPath ($item.FullName + '.meta') -Raw
        if ($meta -notmatch '(?m)^guid: ([a-f0-9]{32})\s*$') { throw $item.FullName }
        if ($guids.ContainsKey($Matches[1])) { throw "Duplicate GUID on $item" }
        $guids[$Matches[1]] = $item.FullName
        if ($item.Extension -eq '.asmdef') { Get-Content $item.FullName -Raw | ConvertFrom-Json | Out-Null }
    }
    $scene = 'Assets/Kitchen/Scenes/Practice.unity'
    $settings = Get-Content ProjectSettings/EditorBuildSettings.asset -Raw
    if ([regex]::Matches($settings,'- enabled:').Count -ne 1 -or
        $settings -notmatch "- enabled: 1\s+path: $([regex]::Escape($scene))\s+guid: ([0-9a-f]{32})" -or
        $guids[$Matches[1]] -ne (Resolve-Path $scene).Path) { throw 'Wrong startup scene' }
    $yaml = Get-Content $scene -Raw
    foreach ($component in 'Camera','AudioListener') {
        if ([regex]::Matches($yaml,"(?m)^${component}:\r?$").Count -ne 1) { throw $component }
    }
    $ids = [regex]::Matches($yaml,'(?m)^--- !u!\d+ &(\d+)') | ForEach-Object { $_.Groups[1].Value }
    foreach ($link in [regex]::Matches($yaml,'\{fileID: (\d+)\}')) {
        $id = $link.Groups[1].Value
        if ($id -ne '0' -and $id -notin $ids) { throw "Unresolved local scene reference $id" }
    }
    $mono = "$Editor\Data\MonoBleedingEdge"
    $refs = "$Editor\Data\Managed\UnityEngine"
    New-Item -Path Logs -ItemType Directory -Force | Out-Null
    & "$mono\bin\mono.exe" "$mono\lib\mono\4.5\mcs.exe" -target:library -out:Logs/FoundationCheck.dll `
        "-r:$refs\UnityEngine.CoreModule.dll" "-r:$refs\UnityEngine.AudioModule.dll" `
        "-r:$refs\UnityEditor.CoreModule.dll" "-r:$mono\lib\mono\4.5\Facades\netstandard.dll" `
        Assets/Kitchen/Editor/FoundationCheck.cs
    if ($LASTEXITCODE) { throw 'Editor check compilation failed' }
    Write-Output 'PASS offline foundation checks.'
    if ($RunningEditor -and $OpenUnity) { throw 'Choose one editor mode.' }
    if ($RunningEditor) {
        if (!(Test-Path Library/EditorInstance.json)) { throw 'Open Game through Unity Hub first.' }
        $token = [guid]::NewGuid().ToString('N')
        Set-Content Library/CheckFoundation.request -Value $token -Encoding ascii -NoNewline
        $deadline = [DateTime]::UtcNow.AddSeconds(45)
        do {
            Start-Sleep -Milliseconds 300
            $reply = Get-Content Library/CheckFoundation.result -Raw -ErrorAction SilentlyContinue
            if ($reply -like "$token *") { break }
        } while ([DateTime]::UtcNow -lt $deadline)
        if ($reply -ne "$token PASS") { throw "Desktop check failed or timed out. Request $token. Response $reply" }
        Write-Output "PASS desktop Unity scene check $token"
    }
    if ($OpenUnity) {
        $log = Join-Path $project "Logs/Foundation-$([guid]::NewGuid()).log"
        $arguments = '-batchmode -nographics -quit -projectPath "{0}" -executeMethod Kitchen.Editor.FoundationCheck.Run -logFile "{1}"' -f $project,$log
        $result = Start-Process "$Editor\Unity.exe" -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
        if ($result.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'PASS Kitchen foundation' -Quiet)) {
            throw "Unity did not pass. See $log"
        }
        Write-Output "PASS Unity scene check. See $log"
    }
} finally {
    Pop-Location
}
