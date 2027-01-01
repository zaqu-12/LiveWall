[CmdletBinding()]
param(
    [string]$OutputDirectory = ''
)

# Builds the static GitHub Pages directory from the committed OfficialFeed content,
# release page, license files and release notes. No external services are required.
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) { $OutputDirectory = Join-Path $repoRoot 'release-site' }
$outputFull = [System.IO.Path]::GetFullPath($OutputDirectory)
$repoFull = [System.IO.Path]::GetFullPath($repoRoot)
if (-not $outputFull.StartsWith($repoFull + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Pages output must stay inside the repository: $outputFull"
}
if (Test-Path -LiteralPath $outputFull) {
    if ((Get-Item -LiteralPath $outputFull -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing to replace a reparse point.' }
    Remove-Item -LiteralPath $outputFull -Recurse -Force
}
New-Item -ItemType Directory -Path $outputFull | Out-Null

function Copy-Tree([string]$Source, [string]$Destination) {
    if (-not (Test-Path -LiteralPath $Source)) { throw "Missing source directory: $Source" }
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    & robocopy $Source $Destination /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -gt 7) { throw "robocopy failed ($LASTEXITCODE) copying $Source" }
}

$official = Join-Path $repoRoot 'src\LiveWall.App\OfficialFeed'
$outputRoot = $outputFull

Copy-Tree (Join-Path $official 'packs') (Join-Path $outputRoot 'packs')
Copy-Tree (Join-Path $official 'covers') (Join-Path $outputRoot 'covers')
Copy-Tree (Join-Path $repoRoot 'licenses') (Join-Path $outputRoot 'licenses')
Copy-Item -LiteralPath (Join-Path $official 'feed.json') -Destination (Join-Path $outputRoot 'feed.json') -Force
Copy-Item -LiteralPath (Join-Path $official 'release.html') -Destination (Join-Path $outputRoot 'release.html') -Force
Copy-Item -LiteralPath (Join-Path $official 'release.html') -Destination (Join-Path $outputRoot 'index.html') -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE') -Destination (Join-Path $outputRoot 'LICENSE') -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'THIRD-PARTY-NOTICES.md') -Destination (Join-Path $outputRoot 'THIRD-PARTY-NOTICES.md') -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'docs\17-release-notes-1.0.0.md') -Destination (Join-Path $outputRoot 'RELEASE-NOTES.md') -Force
[System.IO.File]::WriteAllText((Join-Path $outputRoot '.nojekyll'), '', (New-Object System.Text.UTF8Encoding($false)))

# Online album: manifest and thumbnails are pre-generated into gallery-site; the
# full-resolution images are copied from release-assets/OpenGallery so they enter
# the Pages artifact without being committed twice or added to the installer.
$gallerySite = Join-Path $repoRoot 'gallery-site'
if (-not (Test-Path -LiteralPath (Join-Path $gallerySite 'gallery.json'))) { throw 'gallery-site/gallery.json is missing. Run scripts/build-gallery.py.' }
Copy-Item -LiteralPath (Join-Path $gallerySite 'gallery.json') -Destination (Join-Path $outputRoot 'gallery.json') -Force
Copy-Tree (Join-Path $gallerySite 'thumbs') (Join-Path $outputRoot 'gallery\thumbs')
Copy-Tree (Join-Path $repoRoot 'release-assets\OpenGallery\nature') (Join-Path $outputRoot 'gallery\images\nature')
Copy-Tree (Join-Path $repoRoot 'release-assets\OpenGallery\cosmos') (Join-Path $outputRoot 'gallery\images\cosmos')

$files = @(Get-ChildItem -LiteralPath $outputFull -Recurse -File -Force)
if (@($files | Where-Object { $_.Extension -eq '.pdb' }).Count -gt 0) { throw 'Pages output must not contain pdb files.' }
if (@($files | Where-Object { $_.Name -eq 'feed.json' }).Count -ne 1) { throw 'Pages feed.json missing.' }
if (@($files | Where-Object { $_.Name -eq 'index.html' }).Count -ne 1) { throw 'Pages index.html missing.' }
if (@($files | Where-Object { $_.Name -eq 'gallery.json' }).Count -ne 1) { throw 'Pages gallery.json missing.' }
if (@($files | Where-Object { $_.FullName -match '\\gallery\\thumbs\\' }).Count -ne 17) { throw 'Expected 17 gallery thumbnails in Pages output.' }
if (@($files | Where-Object { $_.FullName -match '\\gallery\\images\\' }).Count -ne 17) { throw 'Expected 17 gallery images in Pages output.' }
Write-Output ("Pages site built: $outputFull")
Write-Output ("Files: $($files.Count)")
Get-ChildItem -LiteralPath $outputFull -Force | Select-Object Name,Length,Mode | Format-Table -AutoSize
