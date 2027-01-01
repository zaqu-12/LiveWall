using System;
using System.Collections.Generic;
using System.Linq;
using LiveWall.Core.Models;

namespace LiveWall.Core.Playback
{
    /// <summary>
    /// Decides which displays should pause for full-screen applications. Desktop,
    /// taskbar, shell surfaces and LiveWall's own windows are not candidates.
    /// </summary>
    public static class FullscreenPolicy
    {
        private static readonly HashSet<string> IgnoredShellClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "Windows.UI.Core.CoreWindow",
            "MultitaskingViewFrame",
            "ForegroundStaging"
        };

        public static bool IsIgnoredShellClass(string className)
        {
            return !string.IsNullOrEmpty(className) && IgnoredShellClasses.Contains(className);
        }

        public static HashSet<string> GetDisplaysToPause(
            IEnumerable<DisplayDescriptor> displays,
            IEnumerable<WindowDescriptor> windows,
            FullscreenPauseMode mode)
        {
            var connected = (displays ?? Enumerable.Empty<DisplayDescriptor>())
                .Where(d => d != null && d.IsValid && d.IsConnected)
                .ToList();
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (connected.Count == 0) return result;

            var candidates = (windows ?? Enumerable.Empty<WindowDescriptor>())
                .Where(IsCandidate)
                .ToList();
            foreach (DisplayDescriptor display in connected)
            {
                if (candidates.Any(window => Covers(window, display))) result.Add(display.Id);
            }
            if (result.Count > 0 && mode == FullscreenPauseMode.AllDisplays)
            {
                return new HashSet<string>(connected.Select(d => d.Id), StringComparer.OrdinalIgnoreCase);
            }
            return result;
        }

        private static bool IsCandidate(WindowDescriptor window)
        {
            if (window == null || !window.IsVisible || window.IsMinimized || window.IsCloaked || window.IsOwnProcess) return false;
            if (window.Width <= 0 || window.Height <= 0) return false;
            return !IsIgnoredShellClass(window.ClassName);
        }

        private static bool Covers(WindowDescriptor window, DisplayDescriptor display)
        {
            return window.X <= display.X
                && window.Y <= display.Y
                && window.X + window.Width >= display.X + display.Width
                && window.Y + window.Height >= display.Y + display.Height;
        }
    }
}
