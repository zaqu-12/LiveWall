using System.Windows;
using System.Windows.Media;

namespace LiveWall.App
{
    /// <summary>
    /// Base window that follows the active theme and applies the Windows 10/11 dark
    /// title-bar attribute. It keeps the native window frame for reliable resizing,
    /// snapping and high-DPI behavior.
    /// </summary>
    public class ChromeWindow : Window
    {
        public ChromeWindow()
        {
            SetResourceReference(BackgroundProperty, "BgBrush");
            SetResourceReference(ForegroundProperty, "TextBrush");
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        }

        protected override void OnSourceInitialized(System.EventArgs e)
        {
            base.OnSourceInitialized(e);
            var app = Application.Current as App;
            ThemeManager.ApplyWindowTitleBar(this, app == null || app.Themes == null || app.Themes.IsDark);
        }
    }
}
