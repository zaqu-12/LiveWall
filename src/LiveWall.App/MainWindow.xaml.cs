using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LiveWall.App.Converters;
using LiveWall.App.Dialogs;
using LiveWall.App.Displays;
using LiveWall.App.Official;
using LiveWall.App.Playback;
using LiveWall.Core;
using LiveWall.Core.Models;
using LiveWall.Core.Official;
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
        private readonly OfficialContentService _official;
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ContextMenuStrip _trayMenu;
        private WinForms.ToolStripMenuItem _trayPauseItem;
        private WinForms.ToolStripMenuItem _trayNextItem;
        private WinForms.ToolStripMenuItem _trayAutoStartItem;
        private Drawing.Icon _trayIconImage;
        private bool _allowExit;
        private bool _trayTipShown;
        private bool _importing;
        private bool _resourcesDisposed;
        private IReadOnlyList<DisplayDescriptor> _displays = new List<DisplayDescriptor>();
        private string _selectedDisplayId;
        private string _nowBarDisplayId;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessWorkingSetSize(IntPtr processHandle, IntPtr minimumWorkingSetSize, IntPtr maximumWorkingSetSize);

        internal MainWindow(
            AppPaths paths,
            LibraryService library,
            SettingsService settings,
            WallpaperPlaybackService playback,
            ThemeManager themes,
            OfficialContentService official,
            bool startHidden)
        {
            _paths = paths;
            _library = library;
            _settings = settings;
            _playback = playback;
            _themes = themes;
            _official = official;
            InitializeComponent();

            NavLibrary.Checked += Nav_Checked;
            NavPlaylists.Checked += Nav_Checked;
            NavDisplays.Checked += Nav_Checked;
            NavFeatured.Checked += Nav_Checked;
            NavGallery.Checked += Nav_Checked;
            NavSettings.Checked += Nav_Checked;
            _playback.StateChanged += Playback_StateChanged;
            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;

            StartupRegistration.RefreshPathIfEnabled(_paths);
            InitializeTray();
            _displays = DisplayCatalog.GetDisplays();
            _selectedDisplayId = ResolveDisplaySelection(_settings.Settings.SelectedDisplayId);
            if (!string.Equals(_selectedDisplayId, _settings.Settings.SelectedDisplayId ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                _settings.SetSelectedDisplay(_selectedDisplayId ?? string.Empty);
            }
            _playback.Initialize(_displays);
            ShowPage("Library");
            UpdatePlaybackUi();
            AppLog.Info("Main window initialized. Library items: " + _library.Wallpapers.Count
                + "; displays: " + _displays.Count
                + "; startup visibility: " + (startHidden ? "tray" : "window"));
        }

        internal AppPaths Paths { get { return _paths; } }
        internal LibraryService Library { get { return _library; } }
        internal SettingsService Settings { get { return _settings; } }
        internal WallpaperPlaybackService Playback { get { return _playback; } }
        internal ThemeManager Themes { get { return _themes; } }
        internal OfficialContentService Official { get { return _official; } }
        internal string BundledOfficialFeedPath { get { return OfficialFeedConfiguration.BundledFeedPath; } }
        internal string DefaultOfficialFeedUrl { get { return OfficialFeedConfiguration.DefaultRemoteFeedUrl; } }
        internal IReadOnlyList<DisplayDescriptor> Displays { get { return _displays; } }
        internal string SelectedDisplayId { get { return _selectedDisplayId; } }
        internal bool IsAutoStartEnabled { get { return StartupRegistration.IsEnabled(); } }

        internal void OnOfficialFeedSourceChanged()
        {
            if (FeaturedPage != null) FeaturedPage.OnFeedSourceChanged();
        }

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
                // The initial folder is only a convenience.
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
                Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Render);
                AppLog.Info("Import requested for " + inputs.Count + " path(s).");
                ImportResult result = _library.ImportPaths(inputs);
                UpdatePlaybackUi();
                if (result.ImportedCount > 0)
                {
                    NavLibrary.IsChecked = true;
                    ShowPage("Library");
                    LibraryPage.SelectWallpaperById(result.Imported[0].Id);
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
            string displayId = _selectedDisplayId;
            if (string.IsNullOrEmpty(displayId) || _displays.All(d => !string.Equals(d.Id, displayId, StringComparison.OrdinalIgnoreCase)))
            {
                MessageDialog.ShowInfo(this, "没有可用的显示器", "当前没有检测到已连接的显示器。");
                return;
            }
            try
            {
                _playback.Start(displayId, item);
            }
            catch (Exception ex)
            {
                AppLog.Error("Applying wallpaper from UI failed", ex);
                MessageDialog.ShowError(this, "无法设为壁纸", ex.Message);
            }
        }

        internal void StopDisplay(string displayId)
        {
            if (string.IsNullOrEmpty(displayId)) return;
            try
            {
                _playback.Stop(displayId);
            }
            catch (Exception ex)
            {
                AppLog.Error("Stopping display failed", ex);
                MessageDialog.ShowError(this, "停止壁纸失败", ex.Message);
            }
        }

        internal bool AdvanceDisplay(string displayId)
        {
            if (string.IsNullOrEmpty(displayId)) return false;
            try
            {
                bool advanced = _playback.AdvanceNow(displayId);
                if (!advanced)
                {
                    MessageDialog.ShowInfo(this, "无法切换到下一张",
                        "这个显示器还没有指定播放列表，或者播放列表为空。请在“显示器”页面为它选择播放列表。");
                }
                return advanced;
            }
            catch (Exception ex)
            {
                AppLog.Error("Advancing display from UI failed", ex);
                MessageDialog.ShowError(this, "无法切换到下一张", ex.Message);
                return false;
            }
        }

        internal void SelectDisplay(string displayId)
        {
            DisplayDescriptor display = _displays.FirstOrDefault(d =>
                string.Equals(d.Id, displayId, StringComparison.OrdinalIgnoreCase));
            if (display == null) return;
            if (!string.Equals(_selectedDisplayId, display.Id, StringComparison.OrdinalIgnoreCase))
            {
                _selectedDisplayId = display.Id;
                _settings.SetSelectedDisplay(display.Id);
            }
            UpdatePlaybackUi();
            LibraryPage.OnDisplayContextChanged();
            DisplaysPage.SyncSelectedDisplayFromMain();
        }

        internal void OpenLibraryForDisplay(string displayId)
        {
            SelectDisplay(displayId);
            if (NavLibrary.IsChecked != true) NavLibrary.IsChecked = true;
            ShowPage("Library");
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
            int playingDisplays = _playback.CountDisplaysShowing(item.Id);
            int playlistCount = _library.GetPlaylistIdsForWallpaper(item.Id).Count;

            string message = "会删除素材库中的副本和缩略图，原文件不受影响。";
            if (playlistCount > 0)
            {
                message += "\n\n这张壁纸同时出现在 " + playlistCount + " 个播放列表中，删除后会从这些列表中移除。";
            }
            if (playingDisplays > 0)
            {
                message += "\n\n这张壁纸正在 " + playingDisplays + " 块显示器上使用：会先停止这些显示器并恢复系统壁纸，再执行删除。";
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
                if (playingDisplays > 0) _playback.StopDisplaysShowing(item.Id);
                _library.DeleteWallpaper(item);
                _settings.ClearWallpaperReference(item.Id);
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

        internal bool SetAutoStart(bool enabled)
        {
            try
            {
                StartupRegistration.SetEnabled(enabled, _paths);
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("Changing Windows startup registration failed", ex);
                MessageDialog.ShowError(this, "无法修改开机自启动",
                    "无法写入当前用户的 Windows 启动项。\n\n" + ex.Message);
                return false;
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
            if (FeaturedPage.Visibility == Visibility.Visible) FeaturedPage.OnShown();
        }

        internal void CollectTemporaryMemory(string reason)
        {
            try
            {
                GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
                GC.WaitForPendingFinalizers();
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, false);
                System.Diagnostics.Process process = System.Diagnostics.Process.GetCurrentProcess();
                bool trimmed = false;
                if (string.Equals(reason, "close to tray", StringComparison.OrdinalIgnoreCase))
                {
                    // Once the window is hidden, paging out unused UI pages is a normal tray
                    // optimization. Video playback continues and active pages fault back in.
                    trimmed = SetProcessWorkingSetSize(process.Handle, new IntPtr(-1), new IntPtr(-1));
                }
                process.Refresh();
                AppLog.Info("Memory maintenance after " + reason + ": managed heap "
                    + (GC.GetTotalMemory(false) / 1048576.0).ToString("0.0") + " MB; working set "
                    + (process.WorkingSet64 / 1048576.0).ToString("0.0") + " MB; trimmed=" + trimmed + ".");
            }
            catch (Exception ex)
            {
                AppLog.Warn("Temporary memory maintenance failed after " + reason + ": " + ex.Message);
            }
        }

        internal void ExitApplication()
        {
            if (_allowExit) return;
            _allowExit = true;
            if (_trayIcon != null) _trayIcon.Visible = false;
            AppLog.Info("Exit requested by user.");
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
            try { SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged; } catch { }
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

        private string ResolveDisplaySelection(string preferred)
        {
            if (!string.IsNullOrEmpty(preferred))
            {
                DisplayDescriptor saved = _displays.FirstOrDefault(d =>
                    string.Equals(d.Id, preferred, StringComparison.OrdinalIgnoreCase));
                if (saved != null) return saved.Id;
            }
            DisplayDescriptor fallback = _displays.FirstOrDefault(d => d.IsPrimary) ?? _displays.FirstOrDefault();
            return fallback == null ? null : fallback.Id;
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            if (_resourcesDisposed) return;
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(RefreshDisplaysAfterSystemChange));
                return;
            }
            RefreshDisplaysAfterSystemChange();
        }

        private void RefreshDisplaysAfterSystemChange()
        {
            if (_resourcesDisposed) return;
            try
            {
                _displays = DisplayCatalog.GetDisplays();
                _playback.RefreshDisplays(_displays);
                string resolved = ResolveDisplaySelection(_selectedDisplayId);
                if (!string.Equals(resolved, _selectedDisplayId, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedDisplayId = resolved;
                    _settings.SetSelectedDisplay(_selectedDisplayId ?? string.Empty);
                }
                AppLog.Info("Display configuration changed. Connected displays: " + _displays.Count);
                LibraryPage.OnDisplayContextChanged();
                DisplaysPage.RefreshAll();
                UpdatePlaybackUi();
            }
            catch (Exception ex)
            {
                AppLog.Error("Handling display configuration change failed", ex);
            }
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            var button = sender as RadioButton;
            if (button != null) ShowPage(button.Tag as string ?? "Library");
        }

        private void ShowPage(string page)
        {
            LibraryPage.Visibility = page == "Library" ? Visibility.Visible : Visibility.Collapsed;
            PlaylistsPage.Visibility = page == "Playlists" ? Visibility.Visible : Visibility.Collapsed;
            DisplaysPage.Visibility = page == "Displays" ? Visibility.Visible : Visibility.Collapsed;
            FeaturedPage.Visibility = page == "Featured" ? Visibility.Visible : Visibility.Collapsed;
            GalleryPage.Visibility = page == "Gallery" ? Visibility.Visible : Visibility.Collapsed;
            SettingsPage.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;
            if (page != "Featured") FeaturedPage.OnHidden();
            if (page == "Playlists") PlaylistsPage.RefreshAll();
            if (page == "Displays") DisplaysPage.RefreshAll();
            if (page == "Featured") FeaturedPage.OnShown();
            if (page == "Gallery") GalleryPage.OnShown();
            if (page == "Settings")
            {
                SettingsPage.RefreshThemeSelection();
                SettingsPage.RefreshPauseSelection();
                SettingsPage.RefreshStartupSelection();
            }
            AppLog.Info("Showing page: " + page);
        }

        private void Playback_StateChanged(object sender, EventArgs e)
        {
            UpdatePlaybackUi();
        }

        private void UpdatePlaybackUi()
        {
            IReadOnlyList<string> activeIds = _playback.ActiveDisplayIds;
            foreach (WallpaperItem item in _library.Wallpapers)
            {
                bool playing = false;
                foreach (string displayId in activeIds)
                {
                    WallpaperItem current = _playback.GetCurrentItem(displayId);
                    if (current != null && string.Equals(current.Id, item.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        playing = true;
                        break;
                    }
                }
                item.IsPlaying = playing;
            }

            string displayForBar = null;
            if (!string.IsNullOrEmpty(_selectedDisplayId) && _playback.GetCurrentItem(_selectedDisplayId) != null)
            {
                displayForBar = _selectedDisplayId;
            }
            if (displayForBar == null && activeIds.Count > 0) displayForBar = activeIds[0];
            WallpaperItem nowItem = displayForBar == null ? null : _playback.GetCurrentItem(displayForBar);
            _nowBarDisplayId = displayForBar;

            if (nowItem != null)
            {
                DisplayDescriptor display = _displays.FirstOrDefault(d =>
                    string.Equals(d.Id, displayForBar, StringComparison.OrdinalIgnoreCase));
                NowTitle.Text = nowItem.Title;
                string meta = nowItem.KindLabel;
                if (!string.IsNullOrEmpty(nowItem.DurationText)) meta += " · " + nowItem.DurationText;
                meta += " · " + (display == null ? "显示器" : display.Label);
                if (_playback.IsPaused(displayForBar)) meta += " · 已暂停";
                NowMeta.Text = meta;
                NowThumb.Source = ImagePathConverter.Load(nowItem.ThumbnailPath);
                NowBar.Visibility = Visibility.Visible;
                NowPauseButton.Content = _playback.IsManuallyPaused ? "继续" : "暂停";
                NowPauseButton.IsEnabled = _playback.HasActiveSessions;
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
            if (DisplaysPage != null) DisplaysPage.OnPlaybackStateChanged();
        }

        private void NowStopButton_Click(object sender, RoutedEventArgs e)
        {
            StopDisplay(_nowBarDisplayId);
        }

        private void NowPauseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _playback.SetManualPaused(!_playback.IsManuallyPaused);
            }
            catch (Exception ex)
            {
                AppLog.Error("Pausing wallpapers from UI failed", ex);
                MessageDialog.ShowError(this, "暂停/继续失败", ex.Message);
            }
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
            FeaturedPage.OnHidden();
            CollectTemporaryMemory("close to tray");
            if (!_trayTipShown && _trayIcon != null)
            {
                _trayTipShown = true;
                try
                {
                    _trayIcon.BalloonTipTitle = "LiveWall 仍在运行";
                    _trayIcon.BalloonTipText = "壁纸会继续播放。双击托盘图标可重新打开主窗口，右键可暂停、下一张或退出。";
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
                _trayPauseItem = new WinForms.ToolStripMenuItem("暂停壁纸");
                _trayPauseItem.Click += delegate { ToggleTrayPause(); };
                _trayNextItem = new WinForms.ToolStripMenuItem("下一张");
                _trayNextItem.Click += delegate { TrayNext(); };
                _trayAutoStartItem = new WinForms.ToolStripMenuItem("开机自启动");
                _trayAutoStartItem.CheckOnClick = false;
                _trayAutoStartItem.Click += delegate { ToggleTrayAutoStart(); };
                var exitItem = new WinForms.ToolStripMenuItem("退出 LiveWall");
                exitItem.Click += delegate { ExitApplication(); };
                _trayMenu.Items.Add(openItem);
                _trayMenu.Items.Add(_trayPauseItem);
                _trayMenu.Items.Add(_trayNextItem);
                _trayMenu.Items.Add(new WinForms.ToolStripSeparator());
                _trayMenu.Items.Add(_trayAutoStartItem);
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
            try
            {
                if (_trayPauseItem != null)
                {
                    _trayPauseItem.Text = _playback.IsManuallyPaused ? "继续壁纸" : "暂停壁纸";
                    _trayPauseItem.Enabled = _playback.HasActiveSessions;
                }
                if (_trayNextItem != null) _trayNextItem.Enabled = _playback.CanAdvanceAny;
                if (_trayAutoStartItem != null) _trayAutoStartItem.Checked = IsAutoStartEnabled;
            }
            catch (Exception ex)
            {
                AppLog.Warn("Updating tray menu state failed: " + ex.Message);
            }
        }

        private void ToggleTrayPause()
        {
            try
            {
                _playback.SetManualPaused(!_playback.IsManuallyPaused);
            }
            catch (Exception ex)
            {
                AppLog.Error("Tray pause toggle failed", ex);
                ShowTrayMessage("暂停操作失败。请打开主窗口查看日志。");
            }
        }

        private void TrayNext()
        {
            int changed = 0;
            bool hadPlaylist = false;
            try
            {
                hadPlaylist = _playback.CanAdvanceAny;
                changed = _playback.AdvanceAllWithPlaylists();
            }
            catch (Exception ex)
            {
                AppLog.Error("Tray next failed", ex);
            }
            if (changed == 0)
            {
                ShowTrayMessage(hadPlaylist
                    ? "下一张未能切换。请打开 LiveWall 查看显示器状态或日志。"
                    : "没有可切换的播放列表。请在“显示器”页面为显示器选择播放列表。");
            }
        }

        private void ToggleTrayAutoStart()
        {
            bool target = !IsAutoStartEnabled;
            if (SetAutoStart(target))
            {
                if (_trayAutoStartItem != null) _trayAutoStartItem.Checked = target;
                SettingsPage.RefreshStartupSelection();
            }
            else if (_trayAutoStartItem != null)
            {
                _trayAutoStartItem.Checked = IsAutoStartEnabled;
            }
        }

        private void ShowTrayMessage(string message)
        {
            try
            {
                if (_trayIcon == null) return;
                _trayIcon.BalloonTipTitle = "LiveWall";
                _trayIcon.BalloonTipText = message;
                _trayIcon.BalloonTipIcon = WinForms.ToolTipIcon.Info;
                _trayIcon.ShowBalloonTip(3000);
            }
            catch (Exception ex)
            {
                AppLog.Warn("Showing tray balloon failed: " + ex.Message);
            }
        }
    }
}
