using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using LiveWall.Prototype.Diagnostics;
using WinForms = System.Windows.Forms;

namespace LiveWall.Prototype
{
    public partial class App : Application
    {
        private MainWindow _mainWindow;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            StartupOptions options = StartupOptions.Parse(e.Args);
            AppLog.Initialize(options.LogDirectory);

            AppLog.Info("===== LiveWall prototype session start =====");
            AppLog.Info("OS: " + Environment.OSVersion.VersionString + "; CLR: " + Environment.Version
                + "; 64-bit process: " + Environment.Is64BitProcess + "; logical CPUs: " + Environment.ProcessorCount);
            AppLog.Info("Process ID: " + System.Diagnostics.Process.GetCurrentProcess().Id
                + "; executable: " + System.Reflection.Assembly.GetExecutingAssembly().Location);
            AppLog.Info("Log directory: " + (AppLog.LogDirectory ?? "<unavailable>"));
            AppLog.Info("Startup options: autoplay=" + options.AutoPlay
                + "; requested video=" + (string.IsNullOrEmpty(options.VideoPath) ? "<auto>" : options.VideoPath));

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

            try
            {
                // Only affects the WinForms controls used for the tray icon and wallpaper host.
                WinForms.Application.EnableVisualStyles();
                WinForms.Application.SetCompatibleTextRenderingDefault(false);
            }
            catch (Exception ex)
            {
                AppLog.Warn("WinForms visual styles were not enabled: " + ex.Message);
            }

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            try
            {
                _mainWindow = new MainWindow(options);
                MainWindow = _mainWindow;
                _mainWindow.Show();
                AppLog.Info("Main window Show() called.");
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to create the main window", ex);
                MessageBox.Show(
                    "LiveWall 原型启动失败：\n" + ex.Message + "\n\n详情已写入日志。",
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                if (_mainWindow != null)
                {
                    _mainWindow.DisposeApplicationResources();
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Error while disposing application resources", ex);
            }

            AppLog.Info("Application exiting. Exit code: " + e.ApplicationExitCode);
            AppLog.Info("===== LiveWall prototype session end =====");
            AppLog.Shutdown();
            base.OnExit(e);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLog.Error("Unhandled dispatcher exception", e.Exception);
            try
            {
                MessageBox.Show(
                    "LiveWall 原型遇到未处理的错误：\n" + e.Exception.Message + "\n\n详情已写入日志。",
                    "LiveWall 原型",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
                // Preserve the original failure in the log even if showing a dialog fails.
            }

            e.Handled = true;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            AppLog.Error("Unhandled AppDomain exception", exception ?? new Exception("Unknown exception object"));
        }
    }
}
