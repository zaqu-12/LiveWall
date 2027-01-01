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

$files = @(Get-ChildItem -LiteralPath $outputFull -Recurse -File -Force)
if (@($files | Where-Object { $_.Extension -eq '.pdb' }).Count -gt 0) { throw 'Pages output must not contain pdb files.' }
if (@($files | Where-Object { $_.Name -eq 'feed.json' }).Count -ne 1) { throw 'Pages feed.json missing.' }
if (@($files | Where-Object { $_.Name -eq 'index.html' }).Count -ne 1) { throw 'Pages index.html missing.' }
Write-Output ("Pages site built: $outputFull")
Write-Output ("Files: $($files.Count)")
Get-ChildItem -LiteralPath $outputFull -Force | Select-Object Name,Length,Mode | Format-Table -AutoSize
