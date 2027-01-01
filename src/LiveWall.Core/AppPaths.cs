using System;
using System.IO;

namespace LiveWall.Core
{
    public sealed class AppPaths
    {
        public AppPaths(string dataRoot)
        {
            DataRoot = Path.GetFullPath(dataRoot);
            LibraryDirectory = Path.Combine(DataRoot, "Library");
            ThumbnailsDirectory = Path.Combine(DataRoot, "Thumbnails");
            LogDirectory = Path.Combine(DataRoot, "Logs");
            DatabasePath = Path.Combine(DataRoot, "library.db");
            SettingsPath = Path.Combine(DataRoot, "settings.json");
            OfficialDirectory = Path.Combine(DataRoot, "Official");
            OfficialPackagesDirectory = Path.Combine(OfficialDirectory, "Packages");
            OfficialCoversDirectory = Path.Combine(OfficialDirectory, "Covers");
            OfficialStagingDirectory = Path.Combine(OfficialDirectory, "Staging");
            OfficialFeedCachePath = Path.Combine(OfficialDirectory, "feed-cache.json");
            OfficialInstalledStatePath = Path.Combine(OfficialDirectory, "installed-packs.json");
        }

        public string DataRoot { get; private set; }
        public string LibraryDirectory { get; private set; }
        public string ThumbnailsDirectory { get; private set; }
        public string LogDirectory { get; private set; }
        public string DatabasePath { get; private set; }
        public string SettingsPath { get; private set; }
        public string OfficialDirectory { get; private set; }
        public string OfficialPackagesDirectory { get; private set; }
        public string OfficialCoversDirectory { get; private set; }
        public string OfficialStagingDirectory { get; private set; }
        public string OfficialFeedCachePath { get; private set; }
        public string OfficialInstalledStatePath { get; private set; }

        public static AppPaths Create(string overrideDataDirectory)
        {
            string root = string.IsNullOrWhiteSpace(overrideDataDirectory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LiveWall")
                : overrideDataDirectory;
            return new AppPaths(root);
        }

        public void EnsureCreated()
        {
            Directory.CreateDirectory(DataRoot);
            Directory.CreateDirectory(LibraryDirectory);
            Directory.CreateDirectory(ThumbnailsDirectory);
            Directory.CreateDirectory(LogDirectory);
            Directory.CreateDirectory(OfficialDirectory);
            Directory.CreateDirectory(OfficialPackagesDirectory);
            Directory.CreateDirectory(OfficialCoversDirectory);
            Directory.CreateDirectory(OfficialStagingDirectory);
        }
    }
}
