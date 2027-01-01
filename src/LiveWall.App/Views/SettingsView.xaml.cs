using System;
using System.Windows;
using System.Windows.Controls;
using LiveWall.Core.Models;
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
