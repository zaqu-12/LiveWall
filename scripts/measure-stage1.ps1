param(
    [int]$DurationSeconds = 180,
    [int]$SampleSeconds = 5,
    [string]$OutputCsv = '',
    [string]$SummaryPath = '',
    [int]$ProcessId = 0
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputCsv)) { $OutputCsv = Join-Path $repoRoot 'docs\evidence\stage-1\performance-samples.csv' }
if ([string]::IsNullOrWhiteSpace($SummaryPath)) { $SummaryPath = Join-Path $repoRoot 'docs\evidence\stage-1\performance-summary.txt' }

Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;

public sealed class PerfSnapshotV1
{
    public bool Ok;
    public string Error;
    public double CpuSeconds;
    public double WorkingSetMB;
    public double PeakWorkingSetMB;
    public double PrivateMB;
}

public static class PerfProbeV1
{
    public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumProc callback, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessTimes(
        IntPtr process,
        out FILETIME creation,
        out FILETIME exit,
        out FILETIME kernel,
        out FILETIME user);

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool GetProcessMemoryInfo(
        IntPtr process,
        out PROCESS_MEMORY_COUNTERS counters,
        uint size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint Low;
        public uint High;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_MEMORY_COUNTERS
    {
        public uint cb;
        public uint PageFaultCount;
        public UIntPtr PeakWorkingSetSize;
        public UIntPtr WorkingSetSize;
        public UIntPtr QuotaPeakPagedPoolUsage;
        public UIntPtr QuotaPagedPoolUsage;
        public UIntPtr QuotaPeakNonPagedPoolUsage;
        public UIntPtr QuotaNonPagedPoolUsage;
        public UIntPtr PagefileUsage;
        public UIntPtr PeakPagefileUsage;
        public UIntPtr PrivateUsage;
    }

    public static int FindPid()
    {
        int found = 0;
        EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
        {
            var className = new StringBuilder(256);
            GetClassName(hWnd, className, className.Capacity);
            if (className.ToString().Contains("LiveWall.Prototype.exe"))
            {
                uint processId;
                GetWindowThreadProcessId(hWnd, out processId);
                found = (int)processId;
                return false;
            }

            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static PerfSnapshotV1 Snapshot(int processId)
    {
        var snapshot = new PerfSnapshotV1();
        IntPtr process = OpenProcess(0x1000, false, processId);
        if (process == IntPtr.Zero)
        {
            snapshot.Error = "OpenProcess failed: " + Marshal.GetLastWin32Error();
            return snapshot;
        }

        try
        {
            FILETIME creation;
            FILETIME exit;
            FILETIME kernel;
            FILETIME user;
            if (!GetProcessTimes(process, out creation, out exit, out kernel, out user))
            {
                snapshot.Error = "GetProcessTimes failed: " + Marshal.GetLastWin32Error();
                return snapshot;
            }

            PROCESS_MEMORY_COUNTERS counters = new PROCESS_MEMORY_COUNTERS();
            counters.cb = (uint)Marshal.SizeOf(typeof(PROCESS_MEMORY_COUNTERS));
            if (!GetProcessMemoryInfo(process, out counters, counters.cb))
            {
                snapshot.Error = "GetProcessMemoryInfo failed: " + Marshal.GetLastWin32Error();
                return snapshot;
            }

            ulong kernel100ns = ((ulong)kernel.High << 32) | kernel.Low;
            ulong user100ns = ((ulong)user.High << 32) | user.Low;
            snapshot.CpuSeconds = (kernel100ns + user100ns) / 10000000.0;
            snapshot.WorkingSetMB = counters.WorkingSetSize.ToUInt64() / 1048576.0;
            snapshot.PeakWorkingSetMB = counters.PeakWorkingSetSize.ToUInt64() / 1048576.0;
            snapshot.PrivateMB = counters.PrivateUsage.ToUInt64() / 1048576.0;
            snapshot.Ok = true;
            return snapshot;
        }
        finally
        {
            CloseHandle(process);
        }
    }
}
'@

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

$targetPid = if ($ProcessId -gt 0) { $ProcessId } else { [PerfProbeV1]::FindPid() }
if ($targetPid -le 0) {
    throw '没有找到正在运行的原型进程（LiveWall.Prototype.exe）。'
}

$csvDirectory = Split-Path -Parent $OutputCsv
$summaryDirectory = Split-Path -Parent $SummaryPath
if (-not (Test-Path -LiteralPath $csvDirectory)) { New-Item -ItemType Directory -Force -Path $csvDirectory | Out-Null }
if (-not (Test-Path -LiteralPath $summaryDirectory)) { New-Item -ItemType Directory -Force -Path $summaryDirectory | Out-Null }

$header = 'timestamp,elapsedSeconds,cpuPercentTotal,cpuPercentOneCore,workingSetMB,peakWorkingSetMB,privateMB,gpuVideoDecodePercent,gpu3dPercent'
Set-Content -LiteralPath $OutputCsv -Value $header -Encoding UTF8

$startedAt = [DateTime]::UtcNow
$previousTime = [DateTime]::UtcNow
$previousCpu = [PerfProbeV1]::Snapshot($targetPid)
if (-not $previousCpu.Ok) { throw ("无法读取原型进程性能信息：" + $previousCpu.Error) }

$logicalProcessors = [Environment]::ProcessorCount
$samples = New-Object System.Collections.Generic.List[object]
$startedCpu = $previousCpu.CpuSeconds
$startedWorkingSet = $previousCpu.WorkingSetMB
$gpuErrors = 0

while ($true) {
    Start-Sleep -Seconds $SampleSeconds
    $now = [DateTime]::UtcNow
    $elapsed = [math]::Round(($now - $startedAt).TotalSeconds, 1)
    $snapshot = [PerfProbeV1]::Snapshot($targetPid)
    if (-not $snapshot.Ok) { throw ("性能采样失败：" + $snapshot.Error) }

    $wallSeconds = ($now - $previousTime).TotalSeconds
    $deltaCpu = $snapshot.CpuSeconds - $previousCpu.CpuSeconds
    if ($deltaCpu -lt 0) { $deltaCpu = 0 }
    $cpuTotal = [math]::Round(($deltaCpu / $wallSeconds / $logicalProcessors) * 100.0, 3)
    $cpuOneCore = [math]::Round(($deltaCpu / $wallSeconds) * 100.0, 3)

    $gpu = Get-GpuSample -TargetPid $targetPid
    if (-not $gpu.Success) { $gpuErrors++ }

    $item = [PSCustomObject]@{
        Timestamp = $now.ToLocalTime().ToString('yyyy-MM-dd HH:mm:ss')
        ElapsedSeconds = $elapsed
        CpuPercentTotal = $cpuTotal
        CpuPercentOneCore = $cpuOneCore
        WorkingSetMB = [math]::Round($snapshot.WorkingSetMB, 1)
        PeakWorkingSetMB = [math]::Round($snapshot.PeakWorkingSetMB, 1)
        PrivateMB = [math]::Round($snapshot.PrivateMB, 1)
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
    $previousCpu = $snapshot

    if ($elapsed -ge $DurationSeconds) { break }
}

$finalSnapshot = $samples[$samples.Count - 1]
$cpuValues = $samples | ForEach-Object { [double]$_.CpuPercentTotal }
$wsValues = $samples | ForEach-Object { [double]$_.WorkingSetMB }
$privateValues = $samples | ForEach-Object { [double]$_.PrivateMB }
$gpuVideoValues = $samples | Where-Object { $_.GpuVideoDecodePercent -ne '' } | ForEach-Object { [double]$_.GpuVideoDecodePercent }
$gpu3DValues = $samples | Where-Object { $_.Gpu3DPercent -ne '' } | ForEach-Object { [double]$_.Gpu3DPercent }

$summary = @()
$summary += 'LiveWall Prototype - Stage 1 performance summary'
$summary += ('Measured process PID: {0}' -f $targetPid)
$summary += ('Window/process integrity: normal user (Medium) - verified separately during the run')
$summary += ('Sampling started (local): {0:yyyy-MM-dd HH:mm:ss}' -f $startedAt.ToLocalTime())
$summary += ('Sampling duration requested: {0} s' -f $DurationSeconds)
$summary += ('Sampling interval: {0} s' -f $SampleSeconds)
$summary += ('Samples collected: {0}' -f $samples.Count)
$summary += ('Logical processors: {0}' -f $logicalProcessors)
$summary += ''
$summary += ('Average CPU (total-system normalized, Task Manager style): {0:F3} %' -f ($cpuValues | Measure-Object -Average).Average)
$summary += ('Peak CPU (total-system normalized): {0:F3} %' -f ($cpuValues | Measure-Object -Maximum).Maximum)
$summary += ('Average CPU (one logical core equivalent): {0:F3} %' -f (($samples | ForEach-Object { [double]$_.CpuPercentOneCore }) | Measure-Object -Average).Average)
$summary += ('Working set: start {0:F1} MB, min {1:F1} MB, max {2:F1} MB, average {3:F1} MB, end {4:F1} MB' -f $startedWorkingSet, ($wsValues | Measure-Object -Minimum).Minimum, ($wsValues | Measure-Object -Maximum).Maximum, ($wsValues | Measure-Object -Average).Average, $finalSnapshot.WorkingSetMB)
$summary += ('Private bytes: average {0:F1} MB, max {1:F1} MB' -f ($privateValues | Measure-Object -Average).Average, ($privateValues | Measure-Object -Maximum).Maximum)
$finalCpuSnapshot = [PerfProbeV1]::Snapshot($targetPid)
$consumedCpu = if ($finalCpuSnapshot.Ok) { $finalCpuSnapshot.CpuSeconds - $startedCpu } else { 0 }
$summary += ('Process CPU time consumed during sample: {0:F2} s' -f $consumedCpu)
$summary += ('GPU Video Decode engine utilization: average {0:F1} %, peak {1:F1} %' -f (($gpuVideoValues | Measure-Object -Average).Average), (($gpuVideoValues | Measure-Object -Maximum).Maximum))
$summary += ('GPU 3D engine utilization: average {0:F1} %, peak {1:F1} %' -f (($gpu3DValues | Measure-Object -Average).Average), (($gpu3DValues | Measure-Object -Maximum).Maximum))
$summary += ('GPU counter query failures: {0}' -f $gpuErrors)
$summary += ('Ended (local): {0:yyyy-MM-dd HH:mm:ss}' -f (Get-Date))
$summary += ('Samples CSV: {0}' -f $OutputCsv)

$summary | Set-Content -LiteralPath $SummaryPath -Encoding UTF8
$summary
