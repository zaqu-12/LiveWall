using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using LiveWall.Prototype.Diagnostics;

namespace LiveWall.Prototype.Desktop
{
    internal static class DesktopAttachment
    {
        public static IntPtr FindOrCreateDesktopHost(out string diagnostics)
        {
            IntPtr progman = NativeMethods.FindWindow("Progman", null);
            if (progman == IntPtr.Zero)
            {
                throw new InvalidOperationException("找不到 Windows 桌面窗口（Progman）。");
            }

            // Some Windows 10 desktops keep SHELLDLL_DefView directly under Progman.
            // Remember that layout for the fallback path below.
            IntPtr shellViewInProgman = FindDescendantShellView(progman);

            IntPtr messageResult;
            string attempts;

            IntPtr firstResult = NativeMethods.SendMessageTimeout(
                progman,
                NativeMethods.WM_SPAWN_WORKER,
                new IntPtr(0xD),
                new IntPtr(0x1),
                0,
                1500,
                out messageResult);
            int firstError = Marshal.GetLastWin32Error();
            attempts = string.Format(
                "0x052C(0xD,0x1)->ret=0x{0:X},lastErr={1}",
                firstResult.ToInt64(),
                firstError);

            IntPtr worker = FindWallpaperWorkerWindow();
            if (worker == IntPtr.Zero)
            {
                IntPtr secondResult = NativeMethods.SendMessageTimeout(
                    progman,
                    NativeMethods.WM_SPAWN_WORKER,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    0,
                    1500,
                    out messageResult);
                int secondError = Marshal.GetLastWin32Error();
                attempts += string.Format(
                    ";0x052C(0,0)->ret=0x{0:X},lastErr={1}",
                    secondResult.ToInt64(),
                    secondError);
                worker = FindWallpaperWorkerWindow();
            }

            diagnostics = string.Format(
                "progman=0x{0:X}, workerW=0x{1:X}, messages={2}",
                progman.ToInt64(),
                worker.ToInt64(),
                attempts);

            if (worker == IntPtr.Zero && shellViewInProgman != IntPtr.Zero)
            {
                // Fallback for desktops that refuse the WorkerW message: when SHELLDLL_DefView
                // is hosted by Progman, try placing the video window at the bottom of Progman.
                diagnostics = string.Format(
                    "progman=0x{0:X}, shellView=0x{1:X} (Progman fallback); messages={2}",
                    progman.ToInt64(),
                    shellViewInProgman.ToInt64(),
                    attempts);
                return progman;
            }

            if (worker == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "未找到可用于壁纸的桌面层（WorkerW）。" + diagnostics);
            }

            return worker;
        }

        private static IntPtr FindDescendantShellView(IntPtr parent)
        {
            IntPtr directChild = NativeMethods.FindWindowEx(parent, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (directChild != IntPtr.Zero)
            {
                return directChild;
            }

            IntPtr result = IntPtr.Zero;
            NativeMethods.EnumChildWindows(parent, delegate(IntPtr child, IntPtr lParam)
            {
                var className = new System.Text.StringBuilder(64);
                NativeMethods.GetClassName(child, className, className.Capacity);
                if (string.Equals(className.ToString(), "SHELLDLL_DefView", StringComparison.Ordinal))
                {
                    result = child;
                    return false;
                }

                return true;
            }, IntPtr.Zero);

            return result;
        }

        private static IntPtr FindWallpaperWorkerWindow()
        {
            IntPtr result = IntPtr.Zero;
            NativeMethods.EnumWindows(delegate(IntPtr topWindow, IntPtr lParam)
            {
                IntPtr shellView = NativeMethods.FindWindowEx(topWindow, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (shellView != IntPtr.Zero)
                {
                    // The WorkerW immediately behind the window that owns the icon view is the wallpaper layer.
                    IntPtr candidate = NativeMethods.FindWindowEx(IntPtr.Zero, topWindow, "WorkerW", null);
                    if (candidate != IntPtr.Zero)
                    {
                        result = candidate;
                        return false;
                    }
                }

                return true;
            }, IntPtr.Zero);
            return result;
        }

        public static void AttachBehindDesktopIcons(IntPtr hostWindow, IntPtr workerWindow, Rectangle bounds)
        {
            var points = new NativeMethods.RECT
            {
                Left = bounds.Left,
                Top = bounds.Top,
                Right = bounds.Right,
                Bottom = bounds.Bottom
            };

            // Convert screen coordinates into coordinates relative to the WorkerW parent.
            NativeMethods.MapWindowPoints(IntPtr.Zero, workerWindow, ref points, 2);

            long style = NativeMethods.GetWindowLongPtr(hostWindow, NativeMethods.GWL_STYLE).ToInt64();
            style &= ~(NativeMethods.WS_POPUP
                | NativeMethods.WS_CAPTION
                | NativeMethods.WS_THICKFRAME
                | NativeMethods.WS_SYSMENU
                | NativeMethods.WS_MINIMIZEBOX
                | NativeMethods.WS_MAXIMIZEBOX);
            style |= NativeMethods.WS_CHILD
                | NativeMethods.WS_VISIBLE
                | NativeMethods.WS_CLIPSIBLINGS
                | NativeMethods.WS_CLIPCHILDREN;
            NativeMethods.SetWindowLongPtr(hostWindow, NativeMethods.GWL_STYLE, new IntPtr(style));

            // Windows 8+ expects WS_CHILD/WS_POPUP to be correct before SetParent is called.
            NativeMethods.SetParent(hostWindow, workerWindow);
            int setParentError = Marshal.GetLastWin32Error();
            IntPtr currentParent = NativeMethods.GetParent(hostWindow);
            if (currentParent != workerWindow)
            {
                throw new Win32Exception(
                    setParentError,
                    string.Format(
                        "无法把壁纸窗口挂到桌面图标后方的桌面层（SetParent 错误码 {0}，期望父窗口 0x{1:X}，实际父窗口 0x{2:X}）。",
                        setParentError,
                        workerWindow.ToInt64(),
                        currentParent.ToInt64()));
            }

            int width = points.Right - points.Left;
            int height = points.Bottom - points.Top;
            uint flags = NativeMethods.SWP_NOACTIVATE
                | NativeMethods.SWP_FRAMECHANGED
                | NativeMethods.SWP_SHOWWINDOW;

            if (!NativeMethods.SetWindowPos(
                hostWindow,
                NativeMethods.HWND_BOTTOM,
                points.Left,
                points.Top,
                width,
                height,
                flags))
            {
                int error = Marshal.GetLastWin32Error();
                throw new Win32Exception(
                    error,
                    string.Format("无法把壁纸窗口定位到桌面显示器范围（Win32 错误码 {0}）。", error));
            }

            NativeMethods.ShowWindow(hostWindow, NativeMethods.SW_SHOWNOACTIVATE);
        }

        public static void TryEnableDarkTitleBar(IntPtr windowHandle)
        {
            if (windowHandle == IntPtr.Zero)
            {
                return;
            }

            try
            {
                int enabled = 1;
                NativeMethods.DwmSetWindowAttribute(
                    windowHandle,
                    NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE,
                    ref enabled,
                    sizeof(int));
            }
            catch
            {
                // Older Windows builds may not expose this attribute; the default title bar is acceptable.
            }
        }

        /// <summary>
        /// Once our own wallpaper host window is removed, the WorkerW wallpaper layer
        /// would otherwise stay black. Ask Windows to reapply the user's currently
        /// configured wallpaper so stopping playback restores the original desktop.
        /// </summary>
        public static void TryRestoreWindowsWallpaper()
        {
            try
            {
                string wallpaperPath = null;
                using (RegistryKey desktopKey = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                {
                    if (desktopKey != null)
                    {
                        wallpaperPath = desktopKey.GetValue("WallPaper") as string;
                    }
                }

                if (string.IsNullOrWhiteSpace(wallpaperPath))
                {
                    AppLog.Info("Wallpaper restore skipped: no image wallpaper is configured.");
                    return;
                }

                if (!File.Exists(wallpaperPath))
                {
                    AppLog.Warn("Wallpaper restore skipped: configured wallpaper file was not found: " + wallpaperPath);
                    return;
                }

                bool restored = NativeMethods.SystemParametersInfo(
                    NativeMethods.SPI_SETDESKWALLPAPER,
                    0,
                    wallpaperPath,
                    NativeMethods.SPIF_UPDATEINIFILE | NativeMethods.SPIF_SENDCHANGE);

                if (restored)
                {
                    AppLog.Info("Original Windows wallpaper reapplied after playback stopped: " + wallpaperPath);
                }
                else
                {
                    AppLog.Warn("Restoring the original Windows wallpaper failed. Win32 error: " + Marshal.GetLastWin32Error());
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Restoring the original Windows wallpaper threw an exception: " + ex.Message);
            }
        }
    }
}
