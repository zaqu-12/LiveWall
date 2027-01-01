using System;
using System.Windows;
using System.Windows.Controls;
using LiveWall.App.Dialogs;
using LiveWall.Core.Models;
using LiveWall.Core.Official;
using LiveWall.Core.Settings;

namespace LiveWall.App.Views
{
    public partial class SettingsView : UserControl
    {
        private bool _ready;
        private bool _syncing;

        public SettingsView()
        {
            InitializeComponent();
            ThemeSystem.Checked += Theme_Checked;
            ThemeDark.Checked += Theme_Checked;
            ThemeLight.Checked += Theme_Checked;
            PauseAffectedRadio.Checked += PauseMode_Checked;
            PauseAllRadio.Checked += PauseMode_Checked;
            AutoStartCheck.Checked += AutoStartCheck_Changed;
            AutoStartCheck.Unchecked += AutoStartCheck_Changed;
            UseBuiltinOfficialFeedCheck.Checked += UseBuiltinOfficialFeedCheck_Changed;
            UseBuiltinOfficialFeedCheck.Unchecked += UseBuiltinOfficialFeedCheck_Changed;
            Loaded += SettingsView_Loaded;
        }

        private MainWindow Main
        {
            get { return (MainWindow)Window.GetWindow(this); }
        }

        private void SettingsView_Loaded(object sender, RoutedEventArgs e)
        {
            _ready = true;
            DataPathText.Text = Main.Paths.DataRoot;
            DataPathText.ToolTip = Main.Paths.DataRoot;
            RefreshThemeSelection();
            RefreshPauseSelection();
            RefreshStartupSelection();
            RefreshOfficialFeedUrlSetting();
        }

        internal void RefreshThemeSelection()
        {
            if (!_ready) return;
            _syncing = true;
            ThemeMode mode = Main.Settings.Theme;
            ThemeSystem.IsChecked = mode == ThemeMode.System;
            ThemeDark.IsChecked = mode == ThemeMode.Dark;
            ThemeLight.IsChecked = mode == ThemeMode.Light;
            _syncing = false;
        }

        private void Theme_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready || _syncing) return;
            ThemeMode mode;
            if (ReferenceEquals(sender, ThemeSystem)) mode = ThemeMode.System;
            else if (ReferenceEquals(sender, ThemeLight)) mode = ThemeMode.Light;
            else mode = ThemeMode.Dark;
            if (Main.Settings.Theme != mode) Main.ChangeTheme(mode);
        }

        internal void RefreshPauseSelection()
        {
            if (!_ready) return;
            _syncing = true;
            FullscreenPauseMode mode = Main.Settings.PauseMode;
            PauseAffectedRadio.IsChecked = mode == FullscreenPauseMode.AffectedDisplay;
            PauseAllRadio.IsChecked = mode == FullscreenPauseMode.AllDisplays;
            _syncing = false;
        }

        internal void RefreshStartupSelection()
        {
            if (!_ready) return;
            _syncing = true;
            AutoStartCheck.IsChecked = Main.IsAutoStartEnabled;
            _syncing = false;
        }

        internal void RefreshOfficialFeedUrlSetting()
        {
            if (!_ready || Main == null) return;
            string url = Main.Settings.OfficialFeedUrl ?? string.Empty;
            _syncing = true;
            if (!string.Equals(OfficialFeedUrlBox.Text, url, StringComparison.Ordinal))
            {
                OfficialFeedUrlBox.Text = url;
            }
            UseBuiltinOfficialFeedCheck.IsChecked = Main.Settings.UseBuiltinOfficialFeed;
            _syncing = false;
            UpdateOfficialFeedUrlStatus(DescribeCurrentFeedSource());
        }

        private string DescribeCurrentFeedSource()
        {
            if (Main.Settings.UseBuiltinOfficialFeed)
            {
                return "当前使用：内置离线目录（仅离线，不联网检查更新）";
            }
            string url = Main.Settings.OfficialFeedUrl ?? string.Empty;
            if (url.Length > 0) return "当前使用自定义源：" + url;
            string defaultUrl = Main.DefaultOfficialFeedUrl;
            if (!string.IsNullOrWhiteSpace(defaultUrl))
            {
                return "当前使用：LiveWall 官方在线源（" + defaultUrl + "）；离线时自动回退内置目录。";
            }
            return "当前使用：内置离线目录（在线官方源尚未配置）";
        }

        private void UpdateOfficialFeedUrlStatus(string text)
        {
            OfficialFeedUrlStatusText.Text = text;
            OfficialFeedUrlStatusText.SetResourceReference(
                TextBlock.ForegroundProperty,
                text.StartsWith("当前使用", StringComparison.Ordinal) ? "Text3Brush" : "AccentTextBrush");
        }

        private void OfficialFeedUrlBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready || _syncing || Main == null) return;
            string current = Main.Settings.OfficialFeedUrl ?? string.Empty;
            string typed = (OfficialFeedUrlBox.Text ?? string.Empty).Trim();
            if (string.Equals(typed, current, StringComparison.OrdinalIgnoreCase))
            {
                UpdateOfficialFeedUrlStatus(DescribeCurrentFeedSource());
            }
            else
            {
                UpdateOfficialFeedUrlStatus("有未保存的更改。保存后请到“官方精选”重新检查更新。");
            }
        }

        private void SaveOfficialFeedUrlButton_Click(object sender, RoutedEventArgs e)
        {
            string typed = (OfficialFeedUrlBox.Text ?? string.Empty).Trim();
            string stored = string.Empty;
            if (typed.Length > 0)
            {
                try
                {
                    Uri uri = OfficialFeedValidator.NormalizeFeedUri(typed);
                    stored = uri.IsFile ? uri.LocalPath : uri.AbsoluteUri;
                }
                catch (Exception ex)
                {
                    MessageDialog.ShowError(Main, "更新源无效", ex.Message);
                    return;
                }
            }
            Main.Settings.SetOfficialFeedSource(stored, false);
            _syncing = true;
            if (!string.Equals(OfficialFeedUrlBox.Text, stored, StringComparison.Ordinal))
            {
                OfficialFeedUrlBox.Text = stored;
            }
            UseBuiltinOfficialFeedCheck.IsChecked = false;
            _syncing = false;
            Main.OnOfficialFeedSourceChanged();
            UpdateOfficialFeedUrlStatus("已保存：" + (stored.Length == 0 ? "LiveWall 官方默认源" : stored) + "。请到“官方精选”重新检查更新。");
        }

        private void ResetOfficialFeedUrlButton_Click(object sender, RoutedEventArgs e)
        {
            Main.Settings.SetOfficialFeedSource(string.Empty, false);
            _syncing = true;
            if (!string.IsNullOrEmpty(OfficialFeedUrlBox.Text)) OfficialFeedUrlBox.Text = string.Empty;
            UseBuiltinOfficialFeedCheck.IsChecked = false;
            _syncing = false;
            Main.OnOfficialFeedSourceChanged();
            UpdateOfficialFeedUrlStatus("已恢复：LiveWall 官方默认源。请到“官方精选”重新检查更新。");
        }

        private void UseBuiltinOfficialFeedCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready || _syncing || Main == null) return;
            Main.Settings.SetUseBuiltinOfficialFeed(UseBuiltinOfficialFeedCheck.IsChecked == true);
            Main.OnOfficialFeedSourceChanged();
            UpdateOfficialFeedUrlStatus(DescribeCurrentFeedSource());
        }

        private void PauseMode_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready || _syncing) return;
            FullscreenPauseMode mode = ReferenceEquals(sender, PauseAllRadio)
                ? FullscreenPauseMode.AllDisplays
                : FullscreenPauseMode.AffectedDisplay;
            if (Main.Settings.PauseMode == mode) return;
            Main.Settings.SetPauseMode(mode);
            Main.Playback.RefreshFullscreenPausesNow();
        }

        private void AutoStartCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready || _syncing) return;
            bool target = AutoStartCheck.IsChecked == true;
            if (!Main.SetAutoStart(target))
            {
                _syncing = true;
                AutoStartCheck.IsChecked = Main.IsAutoStartEnabled;
                _syncing = false;
            }
        }

        private void OpenLibraryButton_Click(object sender, RoutedEventArgs e)
        {
            Main.OpenLibraryFolder();
        }

        private void OpenLogsButton_Click(object sender, RoutedEventArgs e)
        {
            Main.OpenLogFolder();
        }

        private void OpenDataButton_Click(object sender, RoutedEventArgs e)
        {
            Main.OpenDataFolder();
        }

        private void ExitAppButton_Click(object sender, RoutedEventArgs e)
        {
            Main.ExitApplication();
        }
    }
}
