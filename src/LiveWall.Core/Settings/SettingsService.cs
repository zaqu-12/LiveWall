using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace LiveWall.Core.Settings
{
    public sealed class SettingsService
    {
        private readonly string _settingsPath;

        public SettingsService(AppPaths paths)
        {
            _settingsPath = paths.SettingsPath;
            Settings = new AppSettings();
        }

        public AppSettings Settings { get; private set; }

        public ThemeMode Theme
        {
            get
            {
                ThemeMode mode;
                if (Enum.TryParse(Settings.Theme, true, out mode)) return mode;
                return ThemeMode.Dark;
            }
        }

        public void Load()
        {
            Settings = new AppSettings();
            try
            {
                if (!File.Exists(_settingsPath)) return;
                using (var stream = File.OpenRead(_settingsPath))
                {
                    var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    var loaded = serializer.ReadObject(stream) as AppSettings;
                    if (loaded != null)
                    {
                        Settings = loaded;
                    }
                }
                if (string.IsNullOrWhiteSpace(Settings.Theme)) Settings.Theme = "Dark";
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not load settings; using defaults: " + ex.Message);
                Settings = new AppSettings();
            }
        }

        public void SetTheme(ThemeMode mode)
        {
            Settings.Theme = mode.ToString();
            Save();
        }

        private void Save()
        {
            try
            {
                string directory = Path.GetDirectoryName(_settingsPath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                using (var stream = new FileStream(_settingsPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    serializer.WriteObject(stream, Settings);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not save settings: " + ex.Message);
            }
        }
    }
}
