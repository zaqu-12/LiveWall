using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LiveWall.Prototype.Desktop;
using LiveWall.Prototype.Diagnostics;
using LiveWall.Prototype.Playback;
using WinForms = System.Windows.Forms;

namespace LiveWall.Prototype
{
    public partial class MainWindow : Window
    {
        private readonly StartupOptions _options;
        private readonly WallpaperEngine _engine;
        private readonly Brush _accentBrush;
        private readonly Brush _mutedBrush;
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ContextMenuStrip _trayMenu;
        private WinForms.ToolStripMenuItem _toggleMenuItem;
        private string _selectedVideoPath;
        private bool _allowClose;
        private bool _exiting;
        private bool _resourcesDisposed;
        private bool _startupLoadedHandled;
        private bool _hiddenBalloonShown;

        public MainWindow(StartupOptions options)
        {
            _options = options ?? throw new ArgumentNullException("options");
            InitializeComponent();

            _accentBrush = (Brush)FindResource("AccentBrush");
            _mutedBrush = (Brush)FindResource("MutedBrush");

            _engine = new WallpaperEngine();
            _engine.Reattached += Engine_Reattached;

            InitializeTray();
            SelectInitialVideo();
            UpdateUi();
        }

        private void InitializeTray()
        {
            _trayMenu = new WinForms.ContextMenuStrip();
            _trayMenu.Items.Add("打开主窗口", null, TrayOpen_Click);
            _trayMenu.Items.Add(new WinForms.ToolStripSeparator());

            _toggleMenuItem = new WinForms.ToolStripMenuItem("开始壁纸", null, TrayToggle_Click);
            _trayMenu.Items.Add(_toggleMenuItem);

            _trayMenu.Items.Add(new WinForms.ToolStripSeparator());
            _trayMenu.Items.Add("退出 LiveWall", null, TrayExit_Click);

            _trayIcon = new WinForms.NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Text = "LiveWall 原型",
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += TrayIcon_DoubleClick;
            AppLog.Info("Tray icon created. Icon=" + (_trayIcon.Icon != null ? _trayIcon.Icon.Width + "x" + _trayIcon.Icon.Height : "<null>"));
        }

        private void SelectInitialVideo()
        {
            if (!string.IsNullOrWhiteSpace(_options.VideoPath))
            {
                string requestedPath;
                try
                {
                    requestedPath = Path.GetFullPath(_options.VideoPath);
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Requested video path is invalid: " + ex.Message);
                    requestedPath = string.Empty;
                }

                if (!string.IsNullOrEmpty(requestedPath) && File.Exists(requestedPath))
                {
                    SetSelectedVideo(requestedPath);
                }
                else
                {
                    AppLog.Warn("Requested video does not exist: " + _options.VideoPath);
                }
            }

            if (string.IsNullOrEmpty(_selectedVideoPath))
            {
                string defaultClip = TestMediaLocator.TryFindDefaultClip();
                if (!string.IsNullOrEmpty(defaultClip))
                {
                    SetSelectedVideo(defaultClip);
                    AppLog.Info("Using automatically located Stage 1 test clip.");
                }
            }
        }

        private void SetSelectedVideo(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            _selectedVideoPath = Path.GetFullPath(path);
            VideoPathText.Text = _selectedVideoPath;
            VideoPathText.ToolTip = _selectedVideoPath;
            VideoHintText.Text = "支持 MP4 / WebM 本地文件；壁纸默认静音。点击开始后，主窗口会缩到系统托盘。";
            AppLog.Info("Video selected: " + _selectedVideoPath);
            UpdateUi();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (_startupLoadedHandled)
            {
                return;
            }

            _startupLoadedHandled = true;

            try
            {
                IntPtr windowHandle = new WindowInteropHelper(this).Handle;
                DesktopAttachment.TryEnableDarkTitleBar(windowHandle);
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not enable dark title bar: " + ex.Message);
            }

            AppLog.Info("Main window loaded. Visible=" + IsVisible);

            if (_options.AutoPlay)
            {
                Dispatcher.BeginInvoke(new Action(OnAutoplayRequested), DispatcherPriority.ApplicationIdle);
            }
        }

        private void OnAutoplayRequested()
        {
            AppLog.Info("Autoplay requested by command line.");
            if (string.IsNullOrEmpty(_selectedVideoPath) || !File.Exists(_selectedVideoPath))
            {
                AppLog.Warn("Autoplay skipped: no existing video was selected.");
                return;
            }

            StartPlayback(true);
        }

        private void ChooseVideoButton_Click(object sender, RoutedEventArgs e)
        {
            if (_engine.IsPlaying)
            {
                return;
            }

            using (var dialog = new WinForms.OpenFileDialog
            {
                Title = "选择本地视频",
                Filter = "视频文件 (*.mp4;*.webm)|*.mp4;*.webm|所有文件 (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false,
                RestoreDirectory = true
            })
            {
                if (!string.IsNullOrEmpty(_selectedVideoPath) && File.Exists(_selectedVideoPath))
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(_selectedVideoPath);
                    dialog.FileName = Path.GetFileName(_selectedVideoPath);
                }

                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    SetSelectedVideo(dialog.FileName);
                }
            }
        }

        private void StartStopButton_Click(object sender, RoutedEventArgs e)
        {
            if (_engine.IsPlaying)
            {
                StopPlayback();
            }
            else
            {
                StartPlayback(true);
            }
        }

        private void StartPlayback(bool hideWindowWhenStarted)
        {
            if (string.IsNullOrEmpty(_selectedVideoPath) || !File.Exists(_selectedVideoPath))
            {
                AppLog.Warn("Start requested without a valid video.");
                if (!IsVisible)
                {
                    ShowMainWindow();
                }

                MessageBox.Show(
                    this,
                    "请先选择一个存在的视频文件。",
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                AppLog.Info("Starting wallpaper from UI. Video=" + _selectedVideoPath);
                _engine.Start(_selectedVideoPath);
                UpdateUi();
                AppLog.Info("Wallpaper start call completed. Engine playing=" + _engine.IsPlaying);

                if (hideWindowWhenStarted && !_options.KeepWindowVisible)
                {
                    HideToTray(true);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to start wallpaper", ex);
                UpdateUi();

                if (!IsVisible)
                {
                    ShowMainWindow();
                }

                MessageBox.Show(
                    this,
                    "无法开始播放壁纸：\n" + ex.Message + "\n\n详情已写入日志。",
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void StopPlayback()
        {
            try
            {
                AppLog.Info("Stopping wallpaper from UI.");
                _engine.Stop();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error while stopping wallpaper", ex);
                if (!IsVisible)
                {
                    ShowMainWindow();
                }

                MessageBox.Show(
                    this,
                    "停止壁纸时出现错误：\n" + ex.Message + "\n\n详情已写入日志。",
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            UpdateUi();
        }

        private void HideToTray(bool showBalloon)
        {
            if (!IsVisible)
            {
                return;
            }

            Hide();
            AppLog.Info("Main window hidden to tray.");

            if (showBalloon && !_hiddenBalloonShown && _trayIcon != null)
            {
                _hiddenBalloonShown = true;
                try
                {
                    _trayIcon.ShowBalloonTip(
                        2500,
                        "LiveWall 正在运行",
                        "壁纸已显示在桌面图标后方。双击托盘图标可重新打开窗口。",
                        WinForms.ToolTipIcon.Info);
                    AppLog.Info("Tray balloon shown (first time).");
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Could not show tray balloon: " + ex.Message);
                }
            }
        }

        private void ShowMainWindow()
        {
            if (!IsVisible)
            {
                Show();
            }

            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Activate();
            AppLog.Info("Main window shown from tray. Visible=" + IsVisible);
            UpdateUi();
        }

        private void TrayOpen_Click(object sender, EventArgs e)
        {
            ShowMainWindow();
        }

        private void TrayIcon_DoubleClick(object sender, EventArgs e)
        {
            ShowMainWindow();
        }

        private void TrayToggle_Click(object sender, EventArgs e)
        {
            if (_engine.IsPlaying)
            {
                StopPlayback();
                return;
            }

            if (string.IsNullOrEmpty(_selectedVideoPath) || !File.Exists(_selectedVideoPath))
            {
                if (!IsVisible)
                {
                    ShowMainWindow();
                }

                AppLog.Info("Tray start requested without a valid video; showing main window.");
                MessageBox.Show(
                    this,
                    "请先选择一个存在的视频文件，然后重新开始。",
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            StartPlayback(true);
        }

        private void TrayExit_Click(object sender, EventArgs e)
        {
            ExitApplication();
        }

        private void OpenLogsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(AppLog.LogDirectory))
                {
                    Process.Start(AppLog.LogDirectory);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not open log directory: " + ex.Message);
                MessageBox.Show(
                    this,
                    "无法打开日志文件夹：\n" + ex.Message + "\n\n日志路径：" + (AppLog.LogFilePath ?? "<未创建>"),
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            ExitApplication();
        }

        private void UpdateUi()
        {
            bool playing = _engine.IsPlaying;
            bool hasValidVideo = !string.IsNullOrEmpty(_selectedVideoPath) && File.Exists(_selectedVideoPath);

            ChooseVideoButton.IsEnabled = !playing;
            StartStopButton.IsEnabled = true;

            if (playing)
            {
                StatusGlyph.Foreground = _accentBrush;
                StatusText.Text = "壁纸正在桌面后方播放";
                DetailText.Text = "窗口缩到托盘后，壁纸仍会在桌面图标后方循环播放。可从托盘停止，或重新打开本窗口。";
                StartStopButton.Content = "停止壁纸";
                Title = "LiveWall 原型 - 正在播放";
                if (_toggleMenuItem != null) { _toggleMenuItem.Text = "停止壁纸"; }
                if (_trayIcon != null) { _trayIcon.Text = "LiveWall 原型 - 正在播放"; }
            }
            else if (hasValidVideo)
            {
                StatusGlyph.Foreground = _accentBrush;
                StatusText.Text = "准备就绪";
                DetailText.Text = "点击“开始壁纸”后，视频会显示在桌面图标后方，主窗口自动缩到托盘。";
                StartStopButton.Content = "开始壁纸";
                Title = "LiveWall 原型";
                if (_toggleMenuItem != null) { _toggleMenuItem.Text = "开始壁纸"; }
                if (_trayIcon != null) { _trayIcon.Text = "LiveWall 原型"; }
            }
            else
            {
                StatusGlyph.Foreground = _mutedBrush;
                StatusText.Text = "等待选择视频";
                DetailText.Text = "选择一个本地 MP4 或 WebM 文件开始验证。";
                StartStopButton.Content = "开始壁纸";
                Title = "LiveWall 原型";
                if (_toggleMenuItem != null) { _toggleMenuItem.Text = "开始壁纸"; }
                if (_trayIcon != null) { _trayIcon.Text = "LiveWall 原型"; }
            }
        }

        private void Engine_Reattached(object sender, EventArgs e)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { Engine_Reattached(sender, e); }));
                return;
            }

            AppLog.Info("UI notified: wallpaper host reattached. ReattachCount=" + _engine.ReattachCount);
            UpdateUi();

            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.ShowBalloonTip(
                        2500,
                        "壁纸已恢复",
                        "资源管理器重启后，壁纸已自动恢复到桌面图标后方。",
                        WinForms.ToolTipIcon.Info);
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Could not show reattach balloon: " + ex.Message);
                }
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (_allowClose || _exiting)
            {
                return;
            }

            e.Cancel = true;
            AppLog.Info("Main window close requested; minimizing to tray instead.");
            HideToTray(false);
        }

        private void ExitApplication()
        {
            if (_exiting)
            {
                return;
            }

            _exiting = true;
            _allowClose = true;
            AppLog.Info("Exit requested by user.");

            DisposeApplicationResources();

            try
            {
                Close();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error while closing the main window", ex);
            }

            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        internal void DisposeApplicationResources()
        {
            if (_resourcesDisposed)
            {
                return;
            }

            _resourcesDisposed = true;

            try
            {
                _engine.Reattached -= Engine_Reattached;
                _engine.Dispose();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error disposing the wallpaper engine", ex);
            }

            try
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.DoubleClick -= TrayIcon_DoubleClick;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Error disposing tray icon: " + ex.Message);
            }

            try
            {
                if (_trayMenu != null)
                {
                    _trayMenu.Dispose();
                    _trayMenu = null;
                    _toggleMenuItem = null;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Error disposing tray menu: " + ex.Message);
            }

            AppLog.Info("Application resources disposed.");
        }
    }
}
