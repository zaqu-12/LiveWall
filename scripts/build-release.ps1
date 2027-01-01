[CmdletBinding()]
param(
    [string]$Version = '1.0.0',
    [string]$BuildOutput = '',
    [string]$OutputRoot = '',
    [string]$Iscc = '',
    [string]$ReadmePath = '',
    [string]$ReleaseNotesPath = '',
    [switch]$SkipInstaller
)

# Packages the already-built x64 Release output into the portable ZIP and (optionally)
# the unsigned per-user Inno Setup installer. Run this on Windows after building the app.
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version must look like 1.0.0: $Version" }
$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($BuildOutput)) { $BuildOutput = Join-Path $repoRoot 'src\LiveWall.App\bin\Release\net48' }
if ([string]::IsNullOrWhiteSpace($OutputRoot)) { $OutputRoot = Join-Path $repoRoot 'artifacts\stage5' }
if ([string]::IsNullOrWhiteSpace($ReadmePath)) { $ReadmePath = Join-Path $repoRoot 'docs\18-stage-5-run-instructions.md' }
if ([string]::IsNullOrWhiteSpace($ReleaseNotesPath)) { $ReleaseNotesPath = Join-Path $repoRoot 'docs\17-release-notes-1.0.0.md' }
if (-not (Test-Path -LiteralPath (Join-Path $BuildOutput 'LiveWall.exe'))) { throw "Build output not found: $BuildOutput" }
if (-not (Test-Path -LiteralPath $ReadmePath)) { throw "Runtime README not found: $ReadmePath" }
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'LICENSE'))) { throw 'Repository LICENSE is missing.' }
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'THIRD-PARTY-NOTICES.md'))) { throw 'THIRD-PARTY-NOTICES.md is missing.' }
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'release-assets\Samples'))) { throw 'release-assets/Samples is missing.' }
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'installer\LiveWall.iss'))) { throw 'installer/LiveWall.iss is missing.' }

$exeInfo = (Get-Item -LiteralPath (Join-Path $BuildOutput 'LiveWall.exe')).VersionInfo
if (-not $exeInfo.FileVersion.StartsWith($Version + '.', [StringComparison]::Ordinal) -and $exeInfo.FileVersion -ne ($Version + '.0')) {
    throw "Built exe version '$($exeInfo.FileVersion)' does not match requested version $Version."
}

New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null
$outputFull = [System.IO.Path]::GetFullPath($OutputRoot)
$stageName = "LiveWall-$Version-win64"
$stageDir = Join-Path $outputFull $stageName
if (Test-Path -LiteralPath $stageDir) {
    $stageFullCheck = [System.IO.Path]::GetFullPath($stageDir)
    if (-not $stageFullCheck.StartsWith($outputFull + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove staging directory outside output root: $stageFullCheck"
    }
    if ((Get-Item -LiteralPath $stageFullCheck -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "Refusing to remove a reparse point: $stageFullCheck"
    }
    Remove-Item -LiteralPath $stageFullCheck -Recurse -Force
}
New-Item -ItemType Directory -Path $stageDir | Out-Null

function Copy-Tree([string]$Source, [string]$Destination) {
    if (-not (Test-Path -LiteralPath $Source)) { throw "Missing source directory: $Source" }
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    & robocopy $Source $Destination /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -gt 7) { throw "robocopy failed ($LASTEXITCODE) copying $Source" }
}

# Runtime files: only x64 native libraries, never debug symbols or architecture duplicates.
Get-ChildItem -LiteralPath $BuildOutput -File | Where-Object { $_.Extension -ne '.pdb' } |
    ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $stageDir $_.Name) -Force }
Copy-Tree (Join-Path $BuildOutput 'x64') (Join-Path $stageDir 'x64')
Copy-Tree (Join-Path $BuildOutput 'libvlc\win-x64') (Join-Path $stageDir 'libvlc\win-x64')
Copy-Tree (Join-Path $BuildOutput 'OfficialFeed') (Join-Path $stageDir 'OfficialFeed')
Copy-Tree (Join-Path $repoRoot 'release-assets\Samples') (Join-Path $stageDir 'Samples')
Copy-Tree (Join-Path $repoRoot 'licenses') (Join-Path $stageDir 'licenses')

Copy-Item -LiteralPath $ReadmePath -Destination (Join-Path $stageDir 'README.md') -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE') -Destination (Join-Path $stageDir 'LICENSE') -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'THIRD-PARTY-NOTICES.md') -Destination (Join-Path $stageDir 'THIRD-PARTY-NOTICES.md') -Force
if (Test-Path -LiteralPath $ReleaseNotesPath) {
    Copy-Item -LiteralPath $ReleaseNotesPath -Destination (Join-Path $stageDir 'RELEASE-NOTES.md') -Force
}

$files = @(Get-ChildItem -LiteralPath $stageDir -Recurse -File -Force)
$bad = @($files | Where-Object {
    $_.Extension -eq '.pdb' -or $_.FullName -match '\\x86\\|\\libvlc\\win-x86\\|\\arm64\\' -or
    $_.FullName -match '\\libvlc\\win-x64\\win-x64\\' -or $_.FullName -match '\\LiveWall-Stage[1-4]-win64\\'
})
if ($bad.Count -gt 0) {
    $bad | ForEach-Object { Write-Output ("Bad staged file: " + $_.FullName) }
    throw 'Staging contains debug symbols, non-x64 runtime or nested legacy delivery content.'
}
if (@($files | Where-Object { $_.Name -eq 'LibVLCSharp.dll' }).Count -ne 1) { throw 'LibVLCSharp.dll missing from staging.' }
if (@(Get-ChildItem -LiteralPath (Join-Path $stageDir 'Samples') -File).Count -ne 7) { throw 'Expected 7 Samples in staging.' }
if (@(Get-ChildItem -LiteralPath (Join-Path $stageDir 'OfficialFeed') -Recurse -File).Count -ne 9) { throw 'Expected 9 OfficialFeed files in staging.' }

Write-Output ("Staged portable folder: $stageDir")
Write-Output ("Staged files: $($files.Count)")

$zipPath = Join-Path $outputFull "$stageName.zip"
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
Compress-Archive -LiteralPath $stageDir -DestinationPath $zipPath -CompressionLevel Optimal
Write-Output ("Portable ZIP: $zipPath")

$setupPath = $null
if (-not $SkipInstaller) {
    if ([string]::IsNullOrWhiteSpace($Iscc)) {
        $isccCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($isccCommand) { $Iscc = $isccCommand.Source }
        else {
            foreach ($candidate in @(
                'C:\Users\Bin\AppData\Local\Programs\InnoSetup6\ISCC.exe',
                "$env:LOCALAPPDATA\Programs\InnoSetup6\ISCC.exe",
                'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
                'C:\Program Files\Inno Setup 6\ISCC.exe')) {
                if (Test-Path -LiteralPath $candidate) { $Iscc = $candidate; break }
            }
        }
    }
    if ([string]::IsNullOrWhiteSpace($Iscc) -or -not (Test-Path -LiteralPath $Iscc)) { throw 'ISCC.exe was not found. Install Inno Setup 6 or pass -Iscc.' }
    $issPath = Join-Path $repoRoot 'installer\LiveWall.iss'
    & $Iscc "/Q" "/O$outputFull" $issPath
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup compile failed: $LASTEXITCODE" }
    $setupPath = Join-Path $outputFull "LiveWall-$Version-setup.exe"
    if (-not (Test-Path -LiteralPath $setupPath)) { throw "Installer output not found: $setupPath" }
    Write-Output ("Installer: $setupPath")
}

$hashLines = New-Object System.Collections.Generic.List[string]
foreach ($path in @($setupPath, $zipPath) | Where-Object { $_ }) {
    $hashLines.Add(((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + (Split-Path -Leaf $path)))
}
$hashLines.Add(((Get-FileHash -LiteralPath (Join-Path $stageDir 'LiveWall.exe') -Algorithm SHA256).Hash.ToLowerInvariant() + '  LiveWall.exe'))
$hashPath = Join-Path $outputFull 'SHA256SUMS.txt'
[System.IO.File]::WriteAllText($hashPath, ([string]::Join("`n", $hashLines) + "`n"), (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("SHA-256 list: $hashPath")
Get-Content -LiteralPath $hashPath -Encoding UTF8 | ForEach-Object { Write-Output $_ }
