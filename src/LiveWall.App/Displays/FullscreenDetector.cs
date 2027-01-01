using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using LiveWall.App.Desktop;
using LiveWall.Core.Models;
using LiveWall.Core.Playback;

namespace LiveWall.App.Displays
{
    internal sealed class FullscreenDetector
    {
        private const int DwmwaCloaked = 14;
        private readonly int _ownProcessId = Process.GetCurrentProcess().Id;

        public HashSet<string> GetDisplaysToPause(
            IReadOnlyList<DisplayDescriptor> displays,
            FullscreenPauseMode mode)
        {
            var windows = new List<WindowDescriptor>();
            try
            {
                NativeMethods.EnumWindows(delegate(IntPtr handle, IntPtr lParam)
                {
                    if (!NativeMethods.IsWindowVisible(handle)) return true;
                    var rect = new NativeMethods.RECT();
                    if (!NativeMethods.GetWindowRect(handle, out rect)) return true;
                    var className = new StringBuilder(256);
                    NativeMethods.GetClassName(handle, className, className.Capacity);
                    uint processId;
                    NativeMethods.GetWindowThreadProcessId(handle, out processId);
                    int cloaked = 0;
                    try
                    {
                        NativeMethods.DwmGetWindowAttribute(handle, DwmwaCloaked, out cloaked, sizeof(int));
                    }
                    catch
                    {
                        cloaked = 0;
                    }
                    windows.Add(new WindowDescriptor
                    {
                        Handle = handle,
                        ProcessId = (int)processId,
                        ClassName = className.ToString(),
                        X = rect.Left,
                        Y = rect.Top,
                        Width = rect.Right - rect.Left,
                        Height = rect.Bottom - rect.Top,
                        IsVisible = true,
                        IsMinimized = NativeMethods.IsIconic(handle),
                        IsCloaked = cloaked != 0,
                        IsOwnProcess = processId == (uint)_ownProcessId
                    });
                    return true;
                }, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                Core.AppLog.Warn("Fullscreen detection enumeration failed: " + ex.Message);
            }
            return FullscreenPolicy.GetDisplaysToPause(displays, windows, mode);
        }
    }
}
