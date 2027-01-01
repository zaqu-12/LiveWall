using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using LiveWall.Core;

namespace LiveWall.App.Displays
{
    internal static class StartupRegistration
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "LiveWall";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return key != null && !string.IsNullOrWhiteSpace(key.GetValue(ValueName) as string);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not read the Windows startup entry: " + ex.Message);
                return false;
            }
        }

        public static string BuildCommand(AppPaths paths)
        {
            string executable;
            try { executable = Process.GetCurrentProcess().MainModule.FileName; }
            catch { executable = Assembly.GetEntryAssembly().Location; }
            string command = "\"" + executable + "\" --autostart";
            string defaultRoot = AppPaths.Create(null).DataRoot.TrimEnd('\\');
            string currentRoot = paths == null ? defaultRoot : paths.DataRoot.TrimEnd('\\');
            if (!string.Equals(currentRoot, defaultRoot, StringComparison.OrdinalIgnoreCase))
            {
                command += " --data-dir \"" + currentRoot + "\"";
            }
            return command;
        }

        public static void SetEnabled(bool enabled, AppPaths paths)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key == null) throw new InvalidOperationException("无法打开当前用户的启动项注册表。");
                if (enabled) key.SetValue(ValueName, BuildCommand(paths), RegistryValueKind.String);
                else key.DeleteValue(ValueName, false);
            }
            AppLog.Info("Windows startup entry " + (enabled ? "enabled" : "disabled") + ".");
        }

        public static void RefreshPathIfEnabled(AppPaths paths)
        {
            if (!IsEnabled()) return;
            try { SetEnabled(true, paths); }
            catch (Exception ex) { AppLog.Warn("Could not refresh the Windows startup entry path: " + ex.Message); }
        }
    }
}
