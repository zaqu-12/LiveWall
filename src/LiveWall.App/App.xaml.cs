using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using LiveWall.App.Playback;
using LiveWall.Core;
using LiveWall.Core.Official;
using LiveWall.Core.Services;
using LiveWall.Core.Settings;
using WinForms = System.Windows.Forms;

namespace LiveWall.App
{
    public partial class App : Application
    {
        private MainWindow _mainWindow;
        private bool _startupCompleted;
        private Mutex _instanceMutex;
        private bool _ownsInstanceMutex;
        private EventWaitHandle _showWindowEvent;
        private Thread _showListener;
        private volatile bool _stopping;

        public AppPaths Paths { get; private set; }
        public LibraryService Library { get; private set; }
        public SettingsService Settings { get; private set; }
        internal WallpaperPlaybackService Playback { get; private set; }
        internal ThemeManager Themes { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                if (!AcquireSingleInstance())
                {
                    Shutdown(0);
                    return;
                }
                StartupOptions options = StartupOptions.Parse(e.Args);
                Paths = AppPaths.Create(options.DataDirectory);
                Paths.EnsureCreated();
                AppLog.Initialize(Paths.LogDirectory);
                AppLog.Info("===== LiveWall session start =====");
                AppLog.Info("OS: " + Environment.OSVersion.VersionString + "; CLR: " + Environment.Version
                    + "; 64-bit process: " + Environment.Is64BitProcess + "; logical CPUs: " + Environment.ProcessorCount);
                AppLog.Info("Process ID: " + System.Diagnostics.Process.GetCurrentProcess().Id
                    + "; executable: " + Assembly.GetExecutingAssembly().Location);
                AppLog.Info("Data directory: " + Paths.DataRoot + "; log directory: " + AppLog.LogDirectory);
                try
                {
                    AppLog.Info("Monitors: " + string.Join("; ", WinForms.Screen.AllScreens.Select(screen =>
                        string.Format("{0} primary={1} bounds=({2},{3}) {4}x{5}",
                            screen.DeviceName,
                            screen.Primary,
                            screen.Bounds.X,
                            screen.Bounds.Y,
                            screen.Bounds.Width,
                            screen.Bounds.Height))));
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Could not enumerate monitors: " + ex.Message);
                }

                WinForms.Application.EnableVisualStyles();
                WinForms.Application.SetCompatibleTextRenderingDefault(false);
                DispatcherUnhandledException += OnDispatcherUnhandledException;
                AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

                Settings = new SettingsService(Paths);
                Settings.Load();
                AppLog.Info("Settings loaded. Theme mode: " + Settings.Theme);
                Themes = new ThemeManager(this);
                Themes.Initialize(Settings.Theme);

                var repository = new WallpaperRepository(Paths);
                Library = new LibraryService(Paths, repository);
                Library.Initialize();
                AppLog.Info("Library initialized. Wallpapers: " + Library.Wallpapers.Count + "; playlists: " + Library.GetPlaylists().Count);

                Playback = new WallpaperPlaybackService(Dispatcher, Library, Settings);
                var official = new OfficialContentService(Paths, Library);
                _mainWindow = new MainWindow(Paths, Library, Settings, Playback, Themes, official, options.AutoStart);
                MainWindow = _mainWindow;
                if (!options.AutoStart) _mainWindow.Show();
                _startupCompleted = true;
                AppLog.Info(options.AutoStart
                    ? "Auto-start launch: main window remains hidden in the notification area."
                    : "Main window Show() called.");
            }
            catch (Exception ex)
            {
                AppLog.Error("Application startup failed", ex);
                try
                {
                    MessageBox.Show(
                        "LiveWall 启动失败：\n" + ex.Message + "\n\n详情已写入日志。",
                        "LiveWall",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                catch
                {
                    // Preserve the original startup error in the log.
                }
                Shutdown(1);
            }
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            try
            {
                if (_mainWindow != null) _mainWindow.PrepareForSystemShutdown();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Preparing for Windows session end failed: " + ex.Message);
            }
            base.OnSessionEnding(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                if (_mainWindow != null) _mainWindow.DisposeApplicationResources();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error while disposing main window resources", ex);
            }
            try
            {
                if (Themes != null) Themes.Dispose();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Error while disposing theme manager: " + ex.Message);
            }
            StopSingleInstance();

            AppLog.Info("Application exiting. Exit code: " + e.ApplicationExitCode + "; startupCompleted: " + _startupCompleted);
            AppLog.Info("===== LiveWall session end =====");
            AppLog.Shutdown();
            base.OnExit(e);
        }

        private bool AcquireSingleInstance()
        {
            bool createdNew;
            _instanceMutex = new Mutex(true, @"Local\LiveWall.SingleInstance", out createdNew);
            if (!createdNew)
            {
                // A second launch acts as "show the existing LiveWall window", which is
                // particularly useful after the main window has been hidden to the tray.
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    try
                    {
                        using (EventWaitHandle existing = EventWaitHandle.OpenExisting(@"Local\LiveWall.Activate"))
                        {
                            existing.Set();
                        }
                        break;
                    }
                    catch (WaitHandleCannotBeOpenedException)
                    {
                        Thread.Sleep(100);
                    }
                    catch
                    {
                        break;
                    }
                }
                return false;
            }

            _ownsInstanceMutex = true;
            _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\LiveWall.Activate");
            _showListener = new Thread(ShowListenerLoop)
            {
                IsBackground = true,
                Name = "LiveWall activation listener"
            };
            _showListener.Start();
            return true;
        }

        private void ShowListenerLoop()
        {
            while (!_stopping)
            {
                try
                {
                    if (!_showWindowEvent.WaitOne(500)) continue;
                    if (_stopping) break;
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_mainWindow == null) return;
                        _mainWindow.ShowMainWindow();
                        AppLog.Info("Main window restored by a second launch request.");
                    }));
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Single-instance activation listener failed: " + ex.Message);
                    Thread.Sleep(500);
                }
            }
        }

        private void StopSingleInstance()
        {
            _stopping = true;
            try { if (_showWindowEvent != null) _showWindowEvent.Set(); } catch { }
            try { if (_showListener != null) _showListener.Join(1000); } catch { }
            try { if (_showWindowEvent != null) _showWindowEvent.Dispose(); } catch { }
            _showWindowEvent = null;
            try
            {
                if (_ownsInstanceMutex && _instanceMutex != null) _instanceMutex.ReleaseMutex();
            }
            catch
            {
                // The mutex may already have been abandoned during process teardown.
            }
            try { if (_instanceMutex != null) _instanceMutex.Dispose(); } catch { }
            _instanceMutex = null;
            _ownsInstanceMutex = false;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLog.Error("Unhandled dispatcher exception", e.Exception);
            try
            {
                MessageBox.Show(
                    "LiveWall 遇到未处理的错误：\n" + e.Exception.Message + "\n\n详情已写入日志。",
                    "LiveWall",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
                // Keep the original failure in the log even if showing a dialog fails.
            }
            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            AppLog.Error("Unhandled AppDomain exception", exception ?? new Exception("Unknown exception object"));
        }
    }
}
