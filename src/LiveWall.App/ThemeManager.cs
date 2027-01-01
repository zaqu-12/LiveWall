using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using LiveWall.Core;
using LiveWall.Core.Settings;

namespace LiveWall.App
{
    internal sealed class ThemeManager : IDisposable
    {
        private readonly Application _application;
        private ResourceDictionary _themeDictionary;
        private bool _disposed;

        public ThemeManager(Application application)
        {
            _application = application;
            Mode = ThemeMode.Dark;
            IsDark = true;
        }

        public ThemeMode Mode { get; private set; }
        public bool IsDark { get; private set; }
        public event EventHandler ThemeChanged;

        public void Initialize(ThemeMode mode)
        {
            Mode = mode;
            ApplyTheme();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        public void SetMode(ThemeMode mode)
        {
            if (Mode == mode)
            {
                // Even when the mode is unchanged, a system-mode change may be pending.
                if (mode == ThemeMode.System) ApplyTheme();
                return;
            }
            Mode = mode;
            ApplyTheme();
        }

        public void RefreshSystemTheme()
        {
            if (Mode == ThemeMode.System) ApplyTheme();
        }

        private void ApplyTheme()
        {
            bool isDark = Mode == ThemeMode.Dark || (Mode == ThemeMode.System && !IsSystemLightTheme());
            string source = isDark ? "Themes/ThemeDark.xaml" : "Themes/ThemeLight.xaml";
            var dictionary = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
            var merged = _application.Resources.MergedDictionaries;
            if (_themeDictionary != null) merged.Remove(_themeDictionary);
            merged.Insert(0, dictionary);
            _themeDictionary = dictionary;

            bool changed = IsDark != isDark;
            IsDark = isDark;
            foreach (Window window in _application.Windows) ApplyWindowTitleBar(window, isDark);
            AppLog.Info("Theme applied: mode=" + Mode + "; effective=" + (isDark ? "Dark" : "Light"));
            if (changed)
            {
                EventHandler handler = ThemeChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (_disposed || Mode != ThemeMode.System) return;
            _application.Dispatcher.BeginInvoke(new Action(RefreshSystemTheme));
        }

        private static bool IsSystemLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    if (value is int) return (int)value != 0;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not read the Windows app theme: " + ex.Message);
            }
            return false;
        }

        public static void ApplyWindowTitleBar(Window window, bool dark)
        {
            if (window == null) return;
            if (!ApplyWindowTitleBarCore(window, dark)) return;
            // Let the attribute change settle in the message loop, then ask DWM to repaint
            // the non-client frame. This is needed when switching Light <-> Dark live.
            window.Dispatcher.BeginInvoke(
                DispatcherPriority.ApplicationIdle,
                new Action(() => ApplyWindowTitleBarCore(window, dark)));
        }

        private static bool ApplyWindowTitleBarCore(Window window, bool dark)
        {
            try
            {
                IntPtr handle = new WindowInteropHelper(window).Handle;
                if (handle == IntPtr.Zero) return false;
                int enabled = dark ? 1 : 0;
                // Attribute 20 is used by Windows 10 1903+ and Windows 11; 19 by 1809/1903 builds.
                DwmSetWindowAttribute(handle, 20, ref enabled, Marshal.SizeOf(typeof(int)));
                DwmSetWindowAttribute(handle, 19, ref enabled, Marshal.SizeOf(typeof(int)));
                // A false/true non-client activation pair forces Windows 10 to repaint the
                // title bar immediately instead of waiting for a focus/size event.
                SendMessage(handle, WmNcActivate, IntPtr.Zero, IntPtr.Zero);
                SendMessage(handle, WmNcActivate, new IntPtr(1), new IntPtr(-1));
                // The non-client area must be repainted after changing the immersive dark
                // mode while the window is already visible (for example Light -> Dark).
                SetWindowPos(
                    handle,
                    IntPtr.Zero,
                    0,
                    0,
                    0,
                    0,
                    SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
                RedrawWindow(handle, IntPtr.Zero, IntPtr.Zero, RdwInvalidate | RdwFrame | RdwAllChildren | RdwUpdateNow);
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not apply the Windows title bar theme: " + ex.Message);
                return false;
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr hwnd,
            IntPtr hwndInsertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RedrawWindow(IntPtr hwnd, IntPtr updateRect, IntPtr updateRegion, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpFrameChanged = 0x0020;
        private const uint RdwInvalidate = 0x0001;
        private const uint RdwAllChildren = 0x0080;
        private const uint RdwUpdateNow = 0x0100;
        private const uint RdwFrame = 0x0400;
        private const uint WmNcActivate = 0x0086;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }
    }
}
