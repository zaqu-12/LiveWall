using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using LiveWall.Core.Models;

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
                return Enum.TryParse(Settings.Theme, true, out mode) ? mode : ThemeMode.Dark;
            }
        }

        public FullscreenPauseMode PauseMode
        {
            get
            {
                FullscreenPauseMode mode;
                return Enum.TryParse(Settings.FullscreenPauseModeName, true, out mode)
                    ? mode
                    : FullscreenPauseMode.AffectedDisplay;
            }
        }

        public IReadOnlyList<DisplaySettings> Displays
        {
            get { return Settings.Displays; }
        }

        public string OfficialFeedUrl
        {
            get { return Settings.OfficialFeedUrl ?? string.Empty; }
        }

        public bool UseBuiltinOfficialFeed
        {
            get { return Settings.UseBuiltinOfficialFeed; }
        }

        public void Load()
        {
            Settings = new AppSettings();
            try
            {
                if (!File.Exists(_settingsPath)) return;
                // Read as text first so a UTF-8 BOM written by an editor is ignored;
                // the bundled serializer starts at the first byte.
                string text = File.ReadAllText(_settingsPath, Encoding.UTF8);
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text)))
                {
                    var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    var loaded = serializer.ReadObject(stream) as AppSettings;
                    if (loaded != null) Settings = loaded;
                }
                NormalizeSettings();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not load settings; using defaults: " + ex.Message);
                Settings = new AppSettings();
                NormalizeSettings();
            }
        }

        public void SetTheme(ThemeMode mode)
        {
            Settings.Theme = mode.ToString();
            Save();
        }

        public void SetPauseMode(FullscreenPauseMode mode)
        {
            Settings.FullscreenPauseModeName = mode.ToString();
            Save();
        }

        public void SetSelectedDisplay(string monitorId)
        {
            Settings.SelectedDisplayId = monitorId ?? string.Empty;
            Save();
        }

        public void SetOfficialFeedUrl(string url)
        {
            Settings.OfficialFeedUrl = (url ?? string.Empty).Trim();
            Save();
        }

        public void SetOfficialFeedSource(string url, bool useBuiltinOfficialFeed)
        {
            Settings.OfficialFeedUrl = (url ?? string.Empty).Trim();
            Settings.UseBuiltinOfficialFeed = useBuiltinOfficialFeed;
            Save();
        }

        public void SetUseBuiltinOfficialFeed(bool useBuiltin)
        {
            if (Settings.UseBuiltinOfficialFeed == useBuiltin) return;
            Settings.UseBuiltinOfficialFeed = useBuiltin;
            Save();
        }

        public DisplaySettings GetDisplay(string monitorId)
        {
            if (string.IsNullOrWhiteSpace(monitorId)) throw new ArgumentException("显示器标识不能为空。", "monitorId");
            DisplaySettings found = Settings.Displays.FirstOrDefault(d =>
                string.Equals(d.MonitorId, monitorId, StringComparison.OrdinalIgnoreCase));
            if (found == null)
            {
                found = new DisplaySettings { MonitorId = monitorId };
                Settings.Displays.Add(found);
            }
            found.Normalize();
            return found;
        }

        public DisplaySettings FindDisplay(string monitorId)
        {
            if (string.IsNullOrWhiteSpace(monitorId)) return null;
            return Settings.Displays.FirstOrDefault(d =>
                string.Equals(d.MonitorId, monitorId, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Removes stale wallpaper references everywhere; returns the number changed.</summary>
        public int ClearWallpaperReference(string wallpaperId)
        {
            if (string.IsNullOrWhiteSpace(wallpaperId)) return 0;
            int changed = 0;
            foreach (DisplaySettings display in Settings.Displays)
            {
                if (string.Equals(display.WallpaperId, wallpaperId, StringComparison.OrdinalIgnoreCase))
                {
                    display.WallpaperId = string.Empty;
                    changed++;
                }
            }
            if (changed > 0) Save();
            return changed;
        }

        public int ClearPlaylistReference(string playlistId)
        {
            if (string.IsNullOrWhiteSpace(playlistId)) return 0;
            int changed = 0;
            foreach (DisplaySettings display in Settings.Displays)
            {
                if (string.Equals(display.PlaylistId, playlistId, StringComparison.OrdinalIgnoreCase))
                {
                    display.PlaylistId = string.Empty;
                    changed++;
                }
            }
            if (changed > 0) Save();
            return changed;
        }

        public void Save()
        {
            try
            {
                NormalizeSettings();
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

        private void NormalizeSettings()
        {
            if (string.IsNullOrWhiteSpace(Settings.Theme)) Settings.Theme = "Dark";
            FullscreenPauseMode pauseMode;
            if (!Enum.TryParse(Settings.FullscreenPauseModeName, true, out pauseMode))
            {
                pauseMode = FullscreenPauseMode.AffectedDisplay;
            }
            Settings.FullscreenPauseModeName = pauseMode.ToString();
            if (Settings.Displays == null) Settings.Displays = new List<DisplaySettings>();
            var unique = new List<DisplaySettings>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DisplaySettings display in Settings.Displays)
            {
                if (display == null || string.IsNullOrWhiteSpace(display.MonitorId)) continue;
                if (!seen.Add(display.MonitorId)) continue;
                display.Normalize();
                unique.Add(display);
            }
            Settings.Displays = unique;
            Settings.SelectedDisplayId = Settings.SelectedDisplayId ?? string.Empty;
            Settings.OfficialFeedUrl = Settings.OfficialFeedUrl ?? string.Empty;
        }
    }
}
