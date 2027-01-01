using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LiveWall.Core;
using LiveWall.Core.Models;
using LiveWall.Core.Services;
using LiveWall.Core.Settings;

namespace LiveWall.Stage2Harness
{
    internal static class Program
    {
        private static int _failures;

        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string dataDir = args.Length > 0
                ? Path.GetFullPath(args[0])
                : Path.Combine(Path.GetTempPath(), "LiveWallHarness-" + Guid.NewGuid().ToString("N"));
            string samplesDir = args.Length > 1
                ? Path.GetFullPath(args[1])
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "samples");

            if (Directory.Exists(dataDir))
            {
                Directory.Delete(dataDir, true);
            }

            AppPaths paths = AppPaths.Create(dataDir);
            paths.EnsureCreated();
            AppLog.Initialize(paths.LogDirectory);
            AppLog.Info("===== Stage 2 harness start =====");

            try
            {
                RunTests(paths, samplesDir);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FATAL " + ex);
                _failures++;
            }

            Console.WriteLine(_failures == 0
                ? "RESULT: ALL CHECKS PASSED"
                : "RESULT: " + _failures + " CHECK(S) FAILED");
            AppLog.Info("===== Stage 2 harness end: failures=" + _failures + " =====");
            AppLog.Shutdown();
            return _failures == 0 ? 0 : 1;
        }

        private static void RunTests(AppPaths paths, string samplesDir)
        {
            string[] sampleFiles =
            {
                "sample-image-1.png",
                "sample-image-2.jpg",
                "sample-animation.gif",
                "sample-video.mp4",
                "sample-video.webm"
            };

            var availableSamples = new List<string>();
            foreach (string name in sampleFiles)
            {
                string path = Path.Combine(samplesDir, name);
                if (File.Exists(path)) availableSamples.Add(path);
                else if (name != "sample-video.webm") Check(false, "sample present: " + name);
            }
            Check(availableSamples.Count >= 4, "required sample media present (png/jpg/gif/mp4)");
            if (availableSamples.Count < 4) return;

            string importDir = Path.Combine(paths.DataRoot, "Incoming");
            Directory.CreateDirectory(importDir);
            foreach (string sample in availableSamples)
            {
                File.Copy(sample, Path.Combine(importDir, Path.GetFileName(sample)), true);
            }

            string pngIncoming = Path.Combine(importDir, "sample-image-1.png");
            string duplicateIncoming = Path.Combine(importDir, "sample-image-1-copy.png");
            File.Copy(pngIncoming, duplicateIncoming, true);
            string corruptIncoming = Path.Combine(importDir, "corrupt-video.mp4");
            File.WriteAllBytes(corruptIncoming, new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99 });
            string textIncoming = Path.Combine(importDir, "unsupported.txt");
            File.WriteAllText(textIncoming, "not a wallpaper");

            var repository = new WallpaperRepository(paths);
            var library = new LibraryService(paths, repository);
            library.Initialize();
            Check(library.Wallpapers.Count == 0, "fresh library starts empty");

            var inputs = new List<string>();
            inputs.AddRange(availableSamples.Select(f => Path.Combine(importDir, Path.GetFileName(f))));
            inputs.Add(duplicateIncoming);
            inputs.Add(corruptIncoming);
            inputs.Add(textIncoming);

            ImportResult result = library.ImportPaths(inputs);
            Console.WriteLine("Import summary: imported=" + result.ImportedCount + ", duplicates=" + result.DuplicateCount + ", failures=" + result.FailureCount);
            foreach (string duplicate in result.Duplicates) Console.WriteLine("  duplicate: " + duplicate);
            foreach (ImportFailure failure in result.Failures) Console.WriteLine("  failure: " + failure.FileName + " => " + failure.Reason);

            Check(result.ImportedCount == availableSamples.Count, "all supported non-duplicate files imported");
            Check(result.DuplicateCount == 1 && result.Duplicates.Contains("sample-image-1-copy.png"), "duplicate copy skipped and reported");
            Check(result.FailureCount == 2, "corrupt video and unsupported text reported as failures");
            Check(result.Failures.Any(f => f.FileName == "unsupported.txt" && f.Reason.Contains("不支持")), "unsupported file reason is clear");
            Check(library.Wallpapers.Count == availableSamples.Count, "library count matches imports");

            foreach (WallpaperItem item in library.Wallpapers)
            {
                string managedPath = library.GetWallpaperFilePath(item);
                Check(File.Exists(managedPath), "managed copy exists: " + item.StoredFileName);
                Check(!string.IsNullOrEmpty(item.ThumbnailPath) && File.Exists(item.ThumbnailPath) && new FileInfo(item.ThumbnailPath).Length > 100, "thumbnail exists: " + item.Title);
                Check(item.Width > 0 && item.Height > 0, "dimensions read: " + item.Title);
                Check(item.FileSize > 0 && item.ImportSourceIsLocal(), "size/source recorded: " + item.Title);
                if (item.Kind == MediaKind.Video)
                {
                    Check(item.DurationMs > 0, "video duration read: " + item.Title + " (" + item.DurationMs + " ms)");
                    Check(item.FrameRate > 0, "video frame rate read: " + item.Title + " (" + item.FrameRate.ToString("0.##") + ")");
                    if (item.Extension == ".mp4")
                    {
                        Check(Math.Abs(item.FrameRate - 60.0) < 0.1, "MP4 frame rate normalized to 60 fps (stored " + item.FrameRate.ToString("0.##") + ")");
                        Check(item.FrameRateText == "60 fps", "MP4 frame rate label is 60 fps");
                    }
                    else if (item.Extension == ".webm")
                    {
                        Check(Math.Abs(item.FrameRate - 30.0) < 0.1, "WebM frame rate parsed as 30 fps (stored " + item.FrameRate.ToString("0.##") + ")");
                        Check(item.FrameRateText == "30 fps", "WebM frame rate label is 30 fps");
                    }
                }
                if (item.Kind == MediaKind.Gif)
                {
                    Check(item.DurationMs > 0, "gif duration read: " + item.Title + " (" + item.DurationMs + " ms)");
                }
                Check(item.Sha256 != null && item.Sha256.Length == 64, "sha256 stored: " + item.Title);
            }

            WallpaperItem pngItem = library.Wallpapers.First(i => i.Extension == ".png");
            WallpaperItem gifItem = library.Wallpapers.First(i => i.Extension == ".gif");
            WallpaperItem videoItem = library.Wallpapers.First(i => i.Extension == ".mp4");
            string storedPng = library.GetWallpaperFilePath(pngItem);
            string thumbnailPng = pngItem.ThumbnailPath;

            // Original files are no longer needed: the managed copies must remain usable.
            Directory.Delete(importDir, true);
            Check(File.Exists(storedPng) && File.Exists(thumbnailPng), "managed files survive deleting original files");

            // Simulate an application restart with fresh service instances over the same data directory.
            var reloadedRepo = new WallpaperRepository(paths);
            var reloaded = new LibraryService(paths, reloadedRepo);
            reloaded.Initialize();
            Check(reloaded.Wallpapers.Count == availableSamples.Count, "library persists after restart");
            Check(reloaded.Wallpapers.Any(i => i.Id == pngItem.Id && i.Title == pngItem.Title), "wallpaper metadata persists after restart");

            ImportResult duplicateAgain = reloaded.ImportPaths(availableSamples);
            Check(duplicateAgain.ImportedCount == 0, "re-importing existing library yields no imports");
            Check(duplicateAgain.DuplicateCount == availableSamples.Count, "re-importing existing library reports duplicates");

            Check(reloaded.GetPlaylists().Count == 0, "fresh library has no playlists");
            string playlistA = reloaded.CreatePlaylist("测试列表");
            string playlistB = reloaded.CreatePlaylist("  旅行  ");
            var playlists = reloaded.GetPlaylists();
            Check(playlists.Count == 2, "two playlists created");
            Check(playlists.Any(p => p.Name == "旅行"), "playlist names are trimmed");
            CheckThrows<InvalidOperationException>(() => reloaded.CreatePlaylist("测试列表"), "duplicate playlist name rejected");
            CheckThrows<ArgumentException>(() => reloaded.CreatePlaylist("   "), "empty playlist name rejected");

            reloaded.AddToPlaylist(playlistA, pngItem.Id);
            reloaded.AddToPlaylist(playlistA, gifItem.Id);
            reloaded.AddToPlaylist(playlistA, videoItem.Id);
            reloaded.AddToPlaylist(playlistA, pngItem.Id);
            Check(reloaded.GetPlaylistItems(playlistA).Count == 3, "three distinct wallpapers added to playlist");
            Check(reloaded.GetPlaylists().First(p => p.Id == playlistA).ItemCount == 3, "playlist item count persisted");

            reloaded.RenamePlaylist(playlistA, "测试列表-重命名");
            Check(reloaded.GetPlaylists().Any(p => p.Id == playlistA && p.Name == "测试列表-重命名"), "playlist rename persisted");

            reloaded.RemoveFromPlaylist(playlistA, gifItem.Id);
            Check(reloaded.GetPlaylistItems(playlistA).Count == 2, "playlist item removal persisted");
            Check(!reloaded.GetPlaylistItems(playlistA).Any(i => i.Id == gifItem.Id), "removed item absent from playlist");

            reloaded.SetWallpaperPlaylists(videoItem.Id, new[] { playlistA, playlistB });
            Check(reloaded.GetPlaylistIdsForWallpaper(videoItem.Id).SetEquals(new[] { playlistA, playlistB }), "wallpaper can belong to multiple playlists");
            reloaded.SetWallpaperPlaylists(videoItem.Id, new[] { playlistB });
            Check(reloaded.GetPlaylistIdsForWallpaper(videoItem.Id).SetEquals(new[] { playlistB }), "playlist membership can be adjusted");

            string playlistC = reloaded.CreatePlaylist("待删除列表");
            reloaded.AddToPlaylist(playlistC, gifItem.Id);
            reloaded.DeletePlaylist(playlistC);
            Check(reloaded.GetPlaylists().All(p => p.Id != playlistC), "playlist deletion persisted");

            string playlistD = reloaded.CreatePlaylist("级联测试");
            reloaded.AddToPlaylist(playlistD, pngItem.Id);
            reloaded.DeleteWallpaper(pngItem);
            Check(reloaded.Wallpapers.All(i => i.Id != pngItem.Id), "wallpaper deletion updates library");
            Check(!File.Exists(storedPng), "wallpaper deletion removes managed file");
            Check(File.Exists(thumbnailPng) == false, "wallpaper deletion removes thumbnail");
            Check(reloaded.GetPlaylistItems(playlistD).All(i => i.Id != pngItem.Id), "wallpaper deletion cascades playlist items");
            Check(reloaded.GetPlaylists().First(p => p.Id == playlistD).ItemCount == 0, "playlist count updates after wallpaper deletion");

            string playlistE = reloaded.CreatePlaylist("集合替换测试");
            var allIds = reloaded.Wallpapers.Select(i => i.Id).ToList();
            reloaded.SetPlaylistWallpapers(playlistE, allIds.Take(Math.Min(2, allIds.Count)));
            Check(reloaded.GetPlaylistItems(playlistE).Count == Math.Min(2, allIds.Count), "SetPlaylistWallpapers adds selected items");
            reloaded.SetPlaylistWallpapers(playlistE, allIds.Take(1));
            Check(reloaded.GetPlaylistItems(playlistE).Count == 1, "SetPlaylistWallpapers removes unchecked items");

            // Settings persistence.
            var settings = new SettingsService(paths);
            settings.Load();
            Check(settings.Theme == ThemeMode.Dark, "default theme is dark");
            settings.SetTheme(ThemeMode.Light);
            var reloadedSettings = new SettingsService(paths);
            reloadedSettings.Load();
            Check(reloadedSettings.Theme == ThemeMode.Light, "theme setting persists");

            Console.WriteLine("Data directory kept for inspection: " + paths.DataRoot);
        }

        private static void CheckThrows<T>(Action action, string name) where T : Exception
        {
            try
            {
                action();
                Check(false, name + " (no exception)");
            }
            catch (T)
            {
                Check(true, name);
            }
            catch (Exception ex)
            {
                Check(false, name + " (unexpected " + ex.GetType().Name + ")");
            }
        }

        private static void Check(bool condition, string name)
        {
            if (condition)
            {
                Console.WriteLine("PASS  " + name);
            }
            else
            {
                Console.WriteLine("FAIL  " + name);
                _failures++;
            }
        }

        private static bool ImportSourceIsLocal(this WallpaperItem item)
        {
            return item.Source == "本地导入";
        }
    }
}
