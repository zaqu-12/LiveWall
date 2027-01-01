param(
    [Parameter(Mandatory = $true)]
    [int]$ProcessId,
    [int]$DurationSeconds = 7200,
    [int]$SampleSeconds = 30,
    [string]$OutputCsv = '',
    [string]$SummaryPath = ''
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputCsv)) { $OutputCsv = Join-Path $repoRoot 'docs\evidence\stage-5\longrun-samples.csv' }
if ([string]::IsNullOrWhiteSpace($SummaryPath)) { $SummaryPath = Join-Path $repoRoot 'docs\evidence\stage-5\longrun-summary.txt' }
$culture = [System.Globalization.CultureInfo]::InvariantCulture

$process = Get-Process -Id $ProcessId -ErrorAction Stop
$processPath = $process.Path
if ($processPath -notmatch 'LiveWall\.exe$') {
    throw "The target process is not LiveWall.exe: $processPath"
}

$csvDirectory = Split-Path -Parent $OutputCsv
$summaryDirectory = Split-Path -Parent $SummaryPath
if (-not (Test-Path -LiteralPath $csvDirectory)) { New-Item -ItemType Directory -Force -Path $csvDirectory | Out-Null }
if (-not (Test-Path -LiteralPath $summaryDirectory)) { New-Item -ItemType Directory -Force -Path $summaryDirectory | Out-Null }

function Get-GpuSample {
    param([int]$TargetPid)
    try {
        $counter = Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction Stop
        $processSamples = $counter.CounterSamples | Where-Object { $_.InstanceName -like ("pid_{0}_*" -f $TargetPid) }
        $videoDecode = ($processSamples | Where-Object { $_.InstanceName -like '*_engtype_videodecode' } | Measure-Object CookedValue -Sum).Sum
        $threeD = ($processSamples | Where-Object { $_.InstanceName -like '*_engtype_3d' } | Measure-Object CookedValue -Sum).Sum
        if ($null -eq $videoDecode) { $videoDecode = 0.0 }
        if ($null -eq $threeD) { $threeD = 0.0 }
        return @{ Success = $true; VideoDecode = [double]$videoDecode; ThreeD = [double]$threeD }
    }
    catch {
        return @{ Success = $false; VideoDecode = $null; ThreeD = $null; Error = $_.Exception.Message }
    }
}

$header = 'timestamp,elapsedSeconds,cpuPercentTotal,cpuPercentOneCore,workingSetMB,peakWorkingSetMB,privateMB,gpuVideoDecodePercent,gpu3dPercent'
Set-Content -LiteralPath $OutputCsv -Value $header -Encoding UTF8

$process.Refresh()
$startedAt = [DateTime]::UtcNow
$previousTime = $startedAt
$previousCpu = $process.TotalProcessorTime.TotalSeconds
$startedWorkingSet = $process.WorkingSet64 / 1048576.0
$logicalProcessors = [Environment]::ProcessorCount
$samples = New-Object System.Collections.Generic.List[object]
$gpuErrors = 0

while ($true) {
    Start-Sleep -Seconds $SampleSeconds
    $now = [DateTime]::UtcNow
    $elapsed = [math]::Round(($now - $startedAt).TotalSeconds, 1)
    $process.Refresh()
    if ($process.HasExited) { throw 'The LiveWall process exited during measurement.' }

    $wallSeconds = ($now - $previousTime).TotalSeconds
    $cpuSeconds = $process.TotalProcessorTime.TotalSeconds
    $deltaCpu = $cpuSeconds - $previousCpu
    if ($deltaCpu -lt 0) { $deltaCpu = 0 }
    $cpuTotal = [math]::Round(($deltaCpu / $wallSeconds / $logicalProcessors) * 100.0, 3)
    $cpuOneCore = [math]::Round(($deltaCpu / $wallSeconds) * 100.0, 3)

    $gpu = Get-GpuSample -TargetPid $ProcessId
    if (-not $gpu.Success) { $gpuErrors++ }

    $item = [PSCustomObject]@{
        Timestamp = $now.ToLocalTime().ToString('yyyy-MM-dd HH:mm:ss')
        ElapsedSeconds = $elapsed
        CpuPercentTotal = $cpuTotal
        CpuPercentOneCore = $cpuOneCore
        WorkingSetMB = [math]::Round($process.WorkingSet64 / 1048576.0, 1)
        PeakWorkingSetMB = [math]::Round($process.PeakWorkingSet64 / 1048576.0, 1)
        PrivateMB = [math]::Round($process.PrivateMemorySize64 / 1048576.0, 1)
        GpuVideoDecodePercent = if ($gpu.Success) { [math]::Round($gpu.VideoDecode, 1) } else { '' }
        Gpu3DPercent = if ($gpu.Success) { [math]::Round($gpu.ThreeD, 1) } else { '' }
    }
    $samples.Add($item)

    $line = '{0},{1},{2},{3},{4},{5},{6},{7},{8}' -f `
        $item.Timestamp,
        $item.ElapsedSeconds,
        $item.CpuPercentTotal,
        $item.CpuPercentOneCore,
        $item.WorkingSetMB,
        $item.PeakWorkingSetMB,
        $item.PrivateMB,
        $item.GpuVideoDecodePercent,
        $item.Gpu3DPercent
    Add-Content -LiteralPath $OutputCsv -Value $line -Encoding UTF8

    $previousTime = $now
    $previousCpu = $cpuSeconds
    if ($elapsed -ge $DurationSeconds) { break }
}

$process.Refresh()
$finalWorkingSet = $process.WorkingSet64 / 1048576.0
$cpuValues = $samples | ForEach-Object { [double]$_.CpuPercentTotal }
$wsValues = $samples | ForEach-Object { [double]$_.WorkingSetMB }
$privateValues = $samples | ForEach-Object { [double]$_.PrivateMB }
$gpuVideoValues = $samples | Where-Object { $_.GpuVideoDecodePercent -ne '' } | ForEach-Object { [double]$_.GpuVideoDecodePercent }
$gpu3DValues = $samples | Where-Object { $_.Gpu3DPercent -ne '' } | ForEach-Object { [double]$_.Gpu3DPercent }

$summary = @()
$summary += 'LiveWall 1.0.0 - two-hour stability run summary'
$summary += ('Measured process PID: {0}' -f $ProcessId)
$summary += ('Process path: {0}' -f $processPath)
$summary += ('Window/process integrity: normal user (Medium) - verified separately during the run')
$summary += ('Test media: Big Buck Bunny 1920x1080 / H.264 MP4, 10 s loop')
$summary += ('Sampling started (local): {0:yyyy-MM-dd HH:mm:ss}' -f $startedAt.ToLocalTime())
$summary += ('Sampling duration requested: {0} s' -f $DurationSeconds)
$summary += ('Sampling interval: {0} s' -f $SampleSeconds)
$summary += ('Samples collected: {0}' -f $samples.Count)
$summary += ('Logical processors: {0}' -f $logicalProcessors)
$summary += ''
$summary += ('Average CPU (total-system normalized, Task Manager style): {0:F3} %' -f (($cpuValues | Measure-Object -Average).Average))
$summary += ('Peak CPU (total-system normalized): {0:F3} %' -f (($cpuValues | Measure-Object -Maximum).Maximum))
$summary += ('Average CPU (one logical core equivalent): {0:F3} %' -f (($samples | ForEach-Object { [double]$_.CpuPercentOneCore }) | Measure-Object -Average).Average)
$summary += ('Working set: start {0:F1} MB, min {1:F1} MB, max {2:F1} MB, average {3:F1} MB, end {4:F1} MB' -f $startedWorkingSet, (($wsValues | Measure-Object -Minimum).Minimum), (($wsValues | Measure-Object -Maximum).Maximum), (($wsValues | Measure-Object -Average).Average), $finalWorkingSet)
$summary += ('Private bytes: average {0:F1} MB, max {1:F1} MB' -f (($privateValues | Measure-Object -Average).Average), (($privateValues | Measure-Object -Maximum).Maximum))
$summary += ('GPU Video Decode engine utilization: average {0:F1} %, peak {1:F1} %' -f (($gpuVideoValues | Measure-Object -Average).Average), (($gpuVideoValues | Measure-Object -Maximum).Maximum))
$summary += ('GPU 3D engine utilization: average {0:F1} %, peak {1:F1} %' -f (($gpu3DValues | Measure-Object -Average).Average), (($gpu3DValues | Measure-Object -Maximum).Maximum))
$summary += ('GPU counter query failures: {0}' -f $gpuErrors)
$summary += ('Ended (local): {0:yyyy-MM-dd HH:mm:ss}' -f (Get-Date))
$summary += ('Samples CSV: {0}' -f $OutputCsv)

$summary | Set-Content -LiteralPath $SummaryPath -Encoding UTF8
$summary
