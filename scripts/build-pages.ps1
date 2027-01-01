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
$galleryCredits = Join-Path $repoRoot 'release-assets\OpenGallery\CREDITS.md'
if (-not (Test-Path -LiteralPath $galleryCredits)) { throw 'Missing release-assets/OpenGallery/CREDITS.md.' }
Copy-Item -LiteralPath $galleryCredits -Destination (Join-Path $outputRoot 'OPEN-GALLERY-CREDITS.md') -Force
[System.IO.File]::WriteAllText((Join-Path $outputRoot '.nojekyll'), '', (New-Object System.Text.UTF8Encoding($false)))

# Insert the GitHub Pages direct-download section into both page copies. The
# section itself is a UTF-8 fragment so this script stays ASCII-only for
# Windows PowerShell 5.1. The binary downloads are populated from the
# published v1.0.0 Release by .github/workflows/pages.yml; they are not kept
# in Git and are not part of the installer.
$mirrorFragmentPath = Join-Path $PSScriptRoot 'pages-download-mirror.html'
if (-not (Test-Path -LiteralPath $mirrorFragmentPath)) { throw 'Missing scripts/pages-download-mirror.html.' }
$mirrorFragment = [System.IO.File]::ReadAllText($mirrorFragmentPath, [System.Text.Encoding]::UTF8)
foreach ($pageName in @('index.html', 'release.html')) {
    $pagePath = Join-Path $outputRoot $pageName
    $html = [System.IO.File]::ReadAllText($pagePath, [System.Text.Encoding]::UTF8)
    if ($html.Contains('id="pages-downloads"')) { throw "Pages mirror section already present in $pageName." }
    $cardStart = $html.IndexOf('<section class="card">', [StringComparison]::Ordinal)
    if ($cardStart -lt 0) { throw "Download card not found in $pageName." }
    $cardEnd = $html.IndexOf('</section>', $cardStart, [StringComparison]::Ordinal)
    if ($cardEnd -lt 0) { throw "Download card end not found in $pageName." }
    $insertAt = $cardEnd + '</section>'.Length
    $html = $html.Insert($insertAt, "`n" + $mirrorFragment)
    [System.IO.File]::WriteAllText($pagePath, $html, (New-Object System.Text.UTF8Encoding($false)))
}

# Online album: manifest and thumbnails are pre-generated into gallery-site; the
# full-resolution images are copied from release-assets/OpenGallery so they enter
# the Pages artifact without being committed twice or added to the installer.
$gallerySite = Join-Path $repoRoot 'gallery-site'
if (-not (Test-Path -LiteralPath (Join-Path $gallerySite 'gallery.json'))) { throw 'gallery-site/gallery.json is missing. Run scripts/build-gallery.py.' }
Copy-Item -LiteralPath (Join-Path $gallerySite 'gallery.json') -Destination (Join-Path $outputRoot 'gallery.json') -Force
Copy-Tree (Join-Path $gallerySite 'thumbs') (Join-Path $outputRoot 'gallery\thumbs')
$gallerySourceRoot = Join-Path $repoRoot 'release-assets\OpenGallery'
$galleryDirList = @(Get-ChildItem -LiteralPath $gallerySourceRoot -Directory -Force)
if ($galleryDirList.Count -eq 0) { throw 'No gallery category directories found.' }
foreach ($galleryDir in $galleryDirList) {
    Copy-Tree $galleryDir.FullName (Join-Path $outputRoot ('gallery\images\' + $galleryDir.Name))
}

$files = @(Get-ChildItem -LiteralPath $outputFull -Recurse -File -Force)
if (@($files | Where-Object { $_.Extension -eq '.pdb' }).Count -gt 0) { throw 'Pages output must not contain pdb files.' }
if (@($files | Where-Object { $_.Name -eq 'feed.json' }).Count -ne 1) { throw 'Pages feed.json missing.' }
if (@($files | Where-Object { $_.Name -eq 'index.html' }).Count -ne 1) { throw 'Pages index.html missing.' }
if (@($files | Where-Object { $_.Name -eq 'gallery.json' }).Count -ne 1) { throw 'Pages gallery.json missing.' }
$galleryManifest = [System.IO.File]::ReadAllText((Join-Path $outputFull 'gallery.json'), [System.Text.Encoding]::UTF8) | ConvertFrom-Json
$galleryCount = @($galleryManifest.items).Count
if ($galleryCount -lt 1 -or $galleryCount -gt 200) { throw "Unexpected gallery item count: $galleryCount" }
if (@($files | Where-Object { $_.FullName -match '\\gallery\\thumbs\\' }).Count -ne $galleryCount) { throw "Expected $galleryCount gallery thumbnails in Pages output." }
if (@($files | Where-Object { $_.FullName -match '\\gallery\\images\\' }).Count -ne $galleryCount) { throw "Expected $galleryCount gallery images in Pages output." }
if (-not (Test-Path -LiteralPath (Join-Path $outputFull 'OPEN-GALLERY-CREDITS.md'))) { throw 'Open-gallery credits missing in Pages output.' }
foreach ($pageName in @('index.html', 'release.html')) {
    $pageHtml = [System.IO.File]::ReadAllText((Join-Path $outputFull $pageName), [System.Text.Encoding]::UTF8)
    if (-not $pageHtml.Contains('id="pages-downloads"')) { throw "Pages direct-download section missing in $pageName." }
    foreach ($asset in @('downloads/LiveWall-1.0.0-setup.exe', 'downloads/LiveWall-1.0.0-win64.zip', 'downloads/SHA256SUMS.txt')) {
        if (-not $pageHtml.Contains($asset)) { throw "Pages direct-download link missing in $pageName`: $asset" }
    }
}
Write-Output ("Pages site built: $outputFull")
Write-Output ("Files: $($files.Count)")
Get-ChildItem -LiteralPath $outputFull -Force | Select-Object Name,Length,Mode | Format-Table -AutoSize
