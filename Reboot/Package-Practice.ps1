# Run after the windowed player checks. Package only the standalone player and its guide.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$build = Join-Path $root 'Game/Builds/Practice'
$version = (Get-Content "$root/Game/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[-1]
$engine = (Get-Item "$build/UnityPlayer.dll").VersionInfo.ProductVersion
if (!$engine.StartsWith($version)) { throw "Player $engine does not match project $version" }
$output = Join-Path $root "Game/Builds/Breakfast-Resilience-$version.zip"
$filesForStation = Get-Item "$root/Reboot/Station.md"
$files = @(Get-ChildItem -LiteralPath $build -File -Recurse) + @(Get-Item "$root/Play-Crew.cmd","$root/Reboot/Crew.md","$root/Play-OnePan.cmd","$root/Reboot/Listening-Trial.md","$root/Reboot/Plate.md","$root/Reboot/Service.md")
$files += $filesForStation
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($output,'Create')
try {
    foreach ($file in $files) {
        $path = $file.FullName.Substring($root.Length+1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$path,'Fastest') | Out-Null
    }
} finally { $archive.Dispose() }
$archive = [IO.Compression.ZipFile]::OpenRead($output)
try {
    if ($archive.Entries.Count -ne $files.Count) { throw 'Incomplete package' }
    foreach ($entry in $archive.Entries) {
        $stream = $entry.Open()
        try { $hash = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
        if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $root $entry.FullName)).Hash) { throw $entry.FullName }
    }
    Write-Output "Verified $($files.Count) files in $output"
} finally { $archive.Dispose() }
