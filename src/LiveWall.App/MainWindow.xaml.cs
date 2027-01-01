using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LiveWall.App.Converters;
using LiveWall.App.Dialogs;
using LiveWall.App.Playback;
using LiveWall.Core;
using LiveWall.Core.Models;
using LiveWall.Core.Services;
using LiveWall.Core.Settings;
using Microsoft.Win32;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace LiveWall.App
{
    public partial class MainWindow : ChromeWindow
    {
        private readonly AppPaths _paths;
        private readonly LibraryService _library;
        private readonly SettingsService _settings;
        private readonly WallpaperPlaybackService _playback;
        private readonly ThemeManager _themes;
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ContextMenuStrip _trayMenu;
        private WinForms.ToolStripMenuItem _trayResumeItem;
        private WinForms.ToolStripMenuItem _trayStopItem;
        private Drawing.Icon _trayIconImage;
        private bool _allowExit;
        private bool _trayTipShown;
        private bool _importing;
        private bool _resourcesDisposed;
        private string _currentPage = "Library";

        internal MainWindow(
            AppPaths paths,
            LibraryService library,
            SettingsService settings,
            WallpaperPlaybackService playback,
            ThemeManager themes)
        {
            _paths = paths;
            _library = library;
            _settings = settings;
            _playback = playback;
            _themes = themes;
            InitializeComponent();

            NavLibrary.Checked += Nav_Checked;
            NavPlaylists.Checked += Nav_Checked;
            NavSettings.Checked += Nav_Checked;
            _playback.StateChanged += Playback_StateChanged;

            InitializeTray();
            ShowPage("Library");
            UpdatePlaybackUi();
            AppLog.Info("Main window initialized. Library items: " + _library.Wallpapers.Count);
        }

        internal AppPaths Paths { get { return _paths; } }
        internal LibraryService Library { get { return _library; } }
        internal SettingsService Settings { get { return _settings; } }
        internal WallpaperPlaybackService Playback { get { return _playback; } }
        internal ThemeManager Themes { get { return _themes; } }

        internal void ImportFromDialog()
        {
            var dialog = new OpenFileDialog
            {
                Title = "导入壁纸",
                Multiselect = true,
                CheckFileExists = true,
                RestoreDirectory = true,
                Filter = "支持的壁纸|*.mp4;*.webm;*.jpg;*.jpeg;*.png;*.gif|视频文件|*.mp4;*.webm|图片文件|*.jpg;*.jpeg;*.png|GIF 动图|*.gif|所有文件|*.*",
                FilterIndex = 1
            };
            try
            {
                string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (!string.IsNullOrEmpty(pictures) && Directory.Exists(pictures)) dialog.InitialDirectory = pictures;
            }
            catch
            {
                // The default folder is only a convenience.
            }
            if (dialog.ShowDialog(this) == true) ImportPaths(dialog.FileNames);
        }

        internal void ImportPaths(IEnumerable<string> paths)
        {
            if (_importing) return;
            List<string> inputs = (paths ?? Enumerable.Empty<string>())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .ToList();
            if (inputs.Count == 0) return;

            _importing = true;
            ImportOverlay.Visibility = Visibility.Visible;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                // Let the overlay paint before the synchronous import (Shell thumbnail
                // extraction must run on this STA thread).
                Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Render);
                AppLog.Info("Import requested for " + inputs.Count + " path(s).");
                ImportResult result = _library.ImportPaths(inputs);
                UpdatePlaybackUi();
                if (result.ImportedCount > 0)
                {
                    NavLibrary.IsChecked = true;
                    ShowPage("Library");
                    WallpaperItem first = result.Imported[0];
                    LibraryPage.SelectWallpaperById(first.Id);
                }
                ImportSummaryDialog.Show(this, result);
            }
            catch (Exception ex)
            {
                AppLog.Error("Import request failed", ex);
                MessageDialog.ShowError(this, "导入失败", ex.Message);
            }
            finally
            {
                ImportOverlay.Visibility = Visibility.Collapsed;
                Mouse.OverrideCursor = null;
                _importing = false;
            }
        }

        internal void ApplyWallpaper(WallpaperItem item)
        {
            if (item == null) return;
            try
            {
                _playback.Start(item, _library.GetWallpaperFilePath(item));
            }
            catch (Exception ex)
            {
                AppLog.Error("Applying wallpaper from UI failed", ex);
                MessageDialog.ShowError(this, "无法设为壁纸", ex.Message);
            }
        }

        internal void StopPlayback()
        {
            try
            {
                _playback.Stop();
            }
            catch (Exception ex)
            {
                AppLog.Error("Stopping wallpaper from UI failed", ex);
                MessageDialog.ShowError(this, "停止壁纸失败", ex.Message);
            }
        }

        internal void OpenAddToPlaylist(WallpaperItem item)
        {
            if (item == null) return;
            try
            {
                List<string> selected = PlaylistPickerDialog.Show(
                    this,
                    _library,
                    item,
                    _library.GetPlaylistIdsForWallpaper(item.Id));
                if (selected == null) return;
                _library.SetWallpaperPlaylists(item.Id, selected);
            }
            catch (Exception ex)
            {
                AppLog.Error("Updating playlist membership failed", ex);
                MessageDialog.ShowError(this, "无法更新播放列表", ex.Message);
            }
        }

        internal void ConfirmDeleteWallpaper(WallpaperItem item)
        {
            if (item == null) return;
            bool isPlaying = _playback.IsPlaying && _playback.CurrentItem != null
                && string.Equals(_playback.CurrentItem.Id, item.Id, StringComparison.OrdinalIgnoreCase);
            int playlistCount = _library.GetPlaylistIdsForWallpaper(item.Id).Count;

            string message = "会删除素材库中的副本和缩略图，原文件不受影响。";
            if (playlistCount > 0)
            {
                message += "\n\n这张壁纸同时出现在 " + playlistCount + " 个播放列表中，删除后会从这些列表中移除。";
            }
            if (isPlaying)
            {
                message += "\n\n这张壁纸正在播放：会先停止播放并恢复系统壁纸，再执行删除。";
            }

            bool confirmed = MessageDialog.ShowConfirm(
                this,
                "从素材库移除“" + item.Title + "”？",
                message,
                "移除",
                "取消",
                true);
            if (!confirmed) return;

            try
            {
                if (isPlaying) _playback.Stop();
                _library.DeleteWallpaper(item);
                _playback.Forget(item);
            }
            catch (Exception ex)
            {
                AppLog.Error("Deleting wallpaper failed", ex);
                MessageDialog.ShowError(this, "无法移除壁纸", ex.Message);
            }
        }

        internal void ChangeTheme(ThemeMode mode)
        {
            try
            {
                _settings.SetTheme(mode);
                _themes.SetMode(mode);
            }
            catch (Exception ex)
            {
                AppLog.Error("Changing application theme failed", ex);
                MessageDialog.ShowError(this, "无法切换主题", ex.Message);
            }
        }

        internal void OpenDataFolder()
        {
            OpenFolder(_paths.DataRoot);
        }

        internal void OpenLibraryFolder()
        {
            OpenFolder(_paths.LibraryDirectory);
        }

        internal void OpenLogFolder()
        {
            OpenFolder(_paths.LogDirectory);
        }

        private void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "\"" + path + "\"",
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(startInfo);
                AppLog.Info("Opened folder in Explorer: " + path);
            }
            catch (Exception ex)
            {
                AppLog.Error("Opening folder failed: " + path, ex);
                MessageDialog.ShowError(this, "无法打开文件夹", "无法在资源管理器中打开：\n" + path + "\n\n" + ex.Message);
            }
        }

        internal void FocusSearch()
        {
            if (NavLibrary.IsChecked != true) NavLibrary.IsChecked = true;
            ShowPage("Library");
            LibraryPage.FocusSearch();
        }

        internal void ShowMainWindow()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        internal void ExitApplication()
        {
            if (_allowExit) return;
            _allowExit = true;
            if (_trayIcon != null) _trayIcon.Visible = false;
            AppLog.Info("Exit requested from User.");
            Close();
            Application.Current.Shutdown();
        }

        internal void PrepareForSystemShutdown()
        {
            _allowExit = true;
            if (_trayIcon != null) _trayIcon.Visible = false;
        }

        internal void DisposeApplicationResources()
        {
            if (_resourcesDisposed) return;
            _resourcesDisposed = true;
            try
            {
                _playback.StateChanged -= Playback_StateChanged;
                _playback.Dispose();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error while disposing playback", ex);
            }
            try
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
                if (_trayMenu != null)
                {
                    _trayMenu.Dispose();
                    _trayMenu = null;
                }
                if (_trayIconImage != null)
                {
                    _trayIconImage.Dispose();
                    _trayIconImage = null;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Disposing tray resources failed: " + ex.Message);
            }
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            var button = sender as RadioButton;
            if (button != null) ShowPage(button.Tag as string ?? "Library");
        }

        private void ShowPage(string page)
        {
            _currentPage = page;
            LibraryPage.Visibility = page == "Library" ? Visibility.Visible : Visibility.Collapsed;
            PlaylistsPage.Visibility = page == "Playlists" ? Visibility.Visible : Visibility.Collapsed;
            SettingsPage.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;
            if (page == "Playlists") PlaylistsPage.RefreshAll();
            if (page == "Settings") SettingsPage.RefreshThemeSelection();
            AppLog.Info("Showing page: " + page);
        }

        private void Playback_StateChanged(object sender, EventArgs e)
        {
            UpdatePlaybackUi();
        }

        private void UpdatePlaybackUi()
        {
            WallpaperItem current = _playback.IsPlaying ? _playback.CurrentItem : null;
            foreach (WallpaperItem item in _library.Wallpapers)
            {
                item.IsPlaying = current != null
                    && string.Equals(item.Id, current.Id, StringComparison.OrdinalIgnoreCase);
            }

            if (current != null)
            {
                NowTitle.Text = current.Title;
                string meta = current.KindLabel;
                if (!string.IsNullOrEmpty(current.DurationText)) meta += " · " + current.DurationText;
                meta += " · 主显示器";
                NowMeta.Text = meta;
                NowThumb.Source = ImagePathConverter.Load(current.ThumbnailPath);
                NowBar.Visibility = Visibility.Visible;
            }
            else
            {
                NowBar.Visibility = Visibility.Collapsed;
                NowTitle.Text = string.Empty;
                NowMeta.Text = string.Empty;
                NowThumb.Source = null;
            }

            if (LibraryPage != null) LibraryPage.OnPlaybackStateChanged();
            if (PlaylistsPage != null) PlaylistsPage.OnPlaybackStateChanged();
        }

        private void NowStopButton_Click(object sender, RoutedEventArgs e)
        {
            StopPlayback();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                FocusSearch();
                e.Handled = true;
            }
        }

        private void Window_PreviewDragEnter(object sender, DragEventArgs e)
        {
            UpdateDragState(e);
        }

        private void Window_PreviewDragOver(object sender, DragEventArgs e)
        {
            UpdateDragState(e);
        }

        private void Window_PreviewDragLeave(object sender, DragEventArgs e)
        {
            DropOverlay.Visibility = Visibility.Collapsed;
        }

        private void UpdateDragState(DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                if (!_importing) DropOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                e.Effects = DragDropEffects.None;
                DropOverlay.Visibility = Visibility.Collapsed;
            }
            e.Handled = true;
        }

        private void Window_PreviewDrop(object sender, DragEventArgs e)
        {
            DropOverlay.Visibility = Visibility.Collapsed;
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0)
            {
                e.Handled = true;
                ImportPaths(files);
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_allowExit)
            {
                if (_trayIcon != null) _trayIcon.Visible = false;
                return;
            }
            e.Cancel = true;
            Hide();
            if (!_trayTipShown && _trayIcon != null)
            {
                _trayTipShown = true;
                try
                {
                    _trayIcon.BalloonTipTitle = "LiveWall 仍在运行";
                    _trayIcon.BalloonTipText = "壁纸会继续播放。双击托盘图标可重新打开主窗口，右键可停止或退出。";
                    _trayIcon.BalloonTipIcon = WinForms.ToolTipIcon.Info;
                    _trayIcon.ShowBalloonTip(3200);
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Showing tray tip failed: " + ex.Message);
                }
            }
            AppLog.Info("Main window closed to tray.");
        }

        private void InitializeTray()
        {
            try
            {
                _trayIconImage = LoadTrayIcon();
                _trayMenu = new WinForms.ContextMenuStrip();
                var openItem = new WinForms.ToolStripMenuItem("打开 LiveWall");
                openItem.Font = new Drawing.Font(openItem.Font, Drawing.FontStyle.Bold);
                openItem.Click += delegate { ShowMainWindow(); };
                _trayResumeItem = new WinForms.ToolStripMenuItem("开始壁纸");
                _trayResumeItem.Click += delegate { ResumeLastWallpaper(); };
                _trayStopItem = new WinForms.ToolStripMenuItem("停止壁纸");
                _trayStopItem.Click += delegate { StopPlayback(); };
                var exitItem = new WinForms.ToolStripMenuItem("退出 LiveWall");
                exitItem.Click += delegate { ExitApplication(); };
                _trayMenu.Items.Add(openItem);
                _trayMenu.Items.Add(_trayResumeItem);
                _trayMenu.Items.Add(_trayStopItem);
                _trayMenu.Items.Add(new WinForms.ToolStripSeparator());
                _trayMenu.Items.Add(exitItem);
                _trayMenu.Opening += TrayMenu_Opening;

                _trayIcon = new WinForms.NotifyIcon
                {
                    Icon = _trayIconImage,
                    Text = "LiveWall",
                    ContextMenuStrip = _trayMenu,
                    Visible = true
                };
                _trayIcon.DoubleClick += delegate { ShowMainWindow(); };
                AppLog.Info("Tray icon created.");
            }
            catch (Exception ex)
            {
                AppLog.Error("Could not create tray icon; the main window will remain visible.", ex);
            }
        }

        private static Drawing.Icon LoadTrayIcon()
        {
            try
            {
                string executable = Assembly.GetExecutingAssembly().Location;
                Drawing.Icon icon = Drawing.Icon.ExtractAssociatedIcon(executable);
                if (icon != null) return icon;
            }
            catch
            {
                // Fall back to the generic Windows icon below.
            }
            return (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
        }

        private void TrayMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_trayResumeItem != null) _trayResumeItem.Enabled = !_playback.IsPlaying && _playback.LastItem != null;
            if (_trayStopItem != null) _trayStopItem.Enabled = _playback.IsPlaying;
        }

        private void ResumeLastWallpaper()
        {
            if (_playback.IsPlaying) return;
            WallpaperItem last = _playback.LastItem;
            if (last == null) return;
            WallpaperItem existing = _library.Wallpapers.FirstOrDefault(item =>
                string.Equals(item.Id, last.Id, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                _playback.Forget(last);
                return;
            }
            ApplyWallpaper(existing);
        }
    }
}
