using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LiveWall.Core;
using LiveWall.Core.Models;
using LiveWall.Core.Official;
using LiveWall.Core.Services;

namespace LiveWall.Stage4Harness
{
    internal static class Program
    {
        private static int _failures;
        private static int _checks;
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string dataDir = args.Length > 0
                ? Path.GetFullPath(args[0])
                : Path.Combine(Path.GetTempPath(), "LiveWallStage4Harness-" + Guid.NewGuid().ToString("N"));
            if (Directory.Exists(dataDir)) Directory.Delete(dataDir, true);
            string fixtureRoot = Path.Combine(dataDir, "Fixtures");
            Directory.CreateDirectory(fixtureRoot);
            AppPaths loggingPaths = AppPaths.Create(dataDir);
            loggingPaths.EnsureCreated();
            AppLog.Initialize(loggingPaths.LogDirectory);
            AppLog.Info("===== Stage 4 harness start =====");
            Console.WriteLine("===== LiveWall Stage 4 pack/update harness =====");
            try
            {
                RunValidationTests(fixtureRoot);
                RunFileFeedTests(dataDir, fixtureRoot);
                RunHttpUpdateTests(dataDir, fixtureRoot);
                RunIntegrityTests(dataDir, fixtureRoot);
                RunAtomicImportTest(dataDir, fixtureRoot);
                if (args.Length > 1) ValidateBundledFeed(args[1]);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FATAL " + ex);
            }
            Console.WriteLine(_failures == 0
                ? "RESULT: ALL CHECKS PASSED (" + _checks + " checks)"
                : "RESULT: " + _failures + " CHECK(S) FAILED (" + _checks + " checks)");
            AppLog.Info("===== Stage 4 harness end: checks=" + _checks + "; failures=" + _failures + " =====");
            AppLog.Shutdown();
            Console.WriteLine("Data directory kept for inspection: " + dataDir);
            return _failures == 0 ? 0 : 1;
        }

        private static void RunValidationTests(string fixtureRoot)
        {
            string feedRoot = Path.Combine(fixtureRoot, "validation-feed");
            byte[] png = CreateImageBytes(".png", Color.FromArgb(36, 86, 140));
            byte[] jpg = CreateImageBytes(".jpg", Color.FromArgb(212, 140, 70));
            OfficialPack pack = BuildPack(feedRoot, "demo-pack", "演示包", "1.0.0",
                new AssetSpec("极光测试.png", "极光测试", png),
                new AssetSpec("海面测试.jpg", "海面测试", jpg));
            Uri httpsFeed = new Uri("https://example.test/feed.json");

            OfficialFeed feed = OfficialFeedValidator.ParseFeed(SerializeJson(MakeFeed(pack, "0.4.0")), httpsFeed);
            Check(feed.Packs.Count == 1 && feed.Packs[0].Items.Count == 2, "valid feed parses with two items");
            Check(feed.Packs[0].PackageUrl == "https://example.test/packs/demo-pack-1.0.0.zip", "relative package URL resolves against HTTPS feed");
            Check(feed.Packs[0].CoverUrl == "https://example.test/covers/demo-pack.jpg", "relative cover URL resolves against HTTPS feed");
            Check(feed.App.DownloadPageUrl == "https://example.test/release.html", "relative app download page resolves");
            Check(feed.Packs[0].Items[0].Sha256 == OfficialHash.ComputeBytesSha256(png).ToLowerInvariant(), "item SHA-256 is normalized lowercase");
            Check(OfficialFeedValidator.ParseFeed("\uFEFF" + SerializeJson(MakeFeed(pack, "0.4.0")), httpsFeed) != null, "feed with a UTF-8 BOM remains readable");

            OfficialFeed badSchema = MakeFeed(ClonePack(pack), "0.4.0");
            badSchema.SchemaVersion = 2;
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(badSchema), httpsFeed), "unsupported feed schema is rejected");

            OfficialFeed badId = MakeFeed(ClonePack(pack), "0.4.0");
            badId.Packs[0].Id = "Bad_ID";
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(badId), httpsFeed), "invalid pack id is rejected");

            OfficialFeed badHash = MakeFeed(ClonePack(pack), "0.4.0");
            badHash.Packs[0].PackageSha256 = "not-a-sha";
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(badHash), httpsFeed), "invalid package SHA-256 is rejected");

            OfficialFeed traversal = MakeFeed(ClonePack(pack), "0.4.0");
            traversal.Packs[0].Items[0].File = "../evil.png";
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(traversal), httpsFeed), "path traversal item name is rejected");

            OfficialFeed unsupported = MakeFeed(ClonePack(pack), "0.4.0");
            unsupported.Packs[0].Items[0].File = "evil.exe";
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(unsupported), httpsFeed), "unsupported item extension is rejected");

            OfficialFeed duplicateFile = MakeFeed(ClonePack(pack), "0.4.0");
            duplicateFile.Packs[0].Items[1].File = duplicateFile.Packs[0].Items[0].File;
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(duplicateFile), httpsFeed), "duplicate item file name is rejected");

            OfficialFeed remoteToLocal = MakeFeed(ClonePack(pack), "0.4.0");
            remoteToLocal.Packs[0].PackageUrl = "file:///C:/secret.zip";
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(remoteToLocal), httpsFeed), "remote feed cannot point a package at a local file");

            OfficialFeed missingApp = MakeFeed(ClonePack(pack), "0.4.0");
            missingApp.App = null;
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(missingApp), httpsFeed), "feed without app update information is rejected");

            OfficialFeed badAppVersion = MakeFeed(ClonePack(pack), "0.5-beta");
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(badAppVersion), httpsFeed), "non-numeric app version is rejected");

            OfficialFeed partialCover = MakeFeed(ClonePack(pack), "0.4.0");
            partialCover.Packs[0].CoverSha256 = string.Empty;
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(partialCover), httpsFeed), "cover URL without a hash is rejected");

            OfficialFeed noPacks = MakeFeed(ClonePack(pack), "0.4.0");
            noPacks.Packs = new List<OfficialPack>();
            ExpectInvalid(() => OfficialFeedValidator.ParseFeed(SerializeJson(noPacks), httpsFeed), "empty catalog is rejected");

            Check(OfficialFeedValidator.IsNewerVersion("0.5.0", "0.4.0"), "version comparison detects a newer app version");
            Check(!OfficialFeedValidator.IsNewerVersion("0.4.0", "0.4.0.0"), "equal versions with different component counts are not newer");
            Check(!OfficialFeedValidator.IsNewerVersion("0.3.9", "0.4.0"), "older version is not treated as an update");
            Check(!OfficialFeedValidator.IsNewerVersion("bad", "0.4.0"), "invalid candidate version is not an update");
            Check(OfficialFeedValidator.IsSha256(new string('a', 64)) && !OfficialFeedValidator.IsSha256("abc"), "SHA-256 shape check works");
            Uri fileUri = OfficialFeedValidator.NormalizeFeedUri(Path.Combine(fixtureRoot, "validation-feed", "feed.json"));
            Check(fileUri.IsFile && fileUri.LocalPath.EndsWith("feed.json", StringComparison.OrdinalIgnoreCase), "local path normalizes to a file feed URI");
        }

        private static void RunFileFeedTests(string dataDir, string fixtureRoot)
        {
            AppPaths paths = AppPaths.Create(Path.Combine(dataDir, "file-data"));
            paths.EnsureCreated();
            var library = new LibraryService(paths, new WallpaperRepository(paths));
            library.Initialize();
            var service = new OfficialContentService(paths, library);
            string feedRoot = Path.Combine(fixtureRoot, "file-feed");
            byte[] png = CreateImageBytes(".png", Color.FromArgb(20, 110, 125));
            byte[] jpg = CreateImageBytes(".jpg", Color.FromArgb(185, 88, 60));
            OfficialPack built = BuildPack(feedRoot, "sample-originals", "测试精选", "1.0.0",
                new AssetSpec("极光测试.png", "极光测试", png),
                new AssetSpec("海面测试.jpg", "海面测试", jpg));
            string feedPath = WriteFeed(feedRoot, new[] { built }, "0.4.0");

            OfficialCheckResult check = service.CheckForUpdatesAsync(feedPath, CancellationToken.None).GetAwaiter().GetResult();
            Check(!check.UsedCache && check.Warning == null, "file feed check succeeds without cache");
            OfficialPack pack = check.Feed.Packs[0];
            Check(new Uri(pack.PackageUrl).IsFile, "file feed resolves package URL to a local file URI");
            string coverPath = service.EnsureCoverAsync(pack, CancellationToken.None).GetAwaiter().GetResult();
            Check(!string.IsNullOrEmpty(coverPath) && File.Exists(coverPath)
                && string.Equals(OfficialHash.ComputeFileSha256(coverPath), pack.CoverSha256, StringComparison.OrdinalIgnoreCase),
                "cover downloads and matches its SHA-256");
            Check(service.GetCachedCoverPath(pack) == coverPath, "verified cover is available from offline cache");

            var progress = new RecordingProgress();
            OfficialInstallResult first = service.InstallPackAsync(pack, progress, CancellationToken.None).GetAwaiter().GetResult();
            Check(first.ImportedCount == 2 && first.DuplicateCount == 0 && !first.Updated && !first.UsedCachedPackage,
                "file feed package imports both items from a fresh download");
            Check(progress.Values.Count > 0 && Math.Abs(progress.Values[progress.Values.Count - 1].Percent - 100) < 0.01,
                "install progress reaches 100%");
            Check(library.Wallpapers.Count == 2
                && library.Wallpapers.Any(w => w.Title == "极光测试" && w.Source == "官方精选 · 测试精选")
                && library.Wallpapers.Any(w => w.Title == "海面测试" && w.Source == "官方精选 · 测试精选"),
                "manifest titles and official source are recorded in the library");
            InstalledPackRecord record = service.GetInstalledRecord(pack.Id);
            Check(record != null && record.Version == "1.0.0" && record.Assets.Count == 2 && record.Assets.All(a => !string.IsNullOrEmpty(a.WallpaperId)),
                "installed pack state records version and wallpaper ids");
            Check(service.IsPackInstalled(pack) && !service.HasUpdate(pack), "same-version pack is installed and has no update");
            Check(File.Exists(service.GetPackageCachePath(pack)) && service.HasUsableCachedPackage(pack),
                "verified package remains in offline cache");
            Check(Directory.GetDirectories(paths.OfficialStagingDirectory).Length == 0, "staging directory is cleaned after install");

            var secondLibrary = new LibraryService(AppPaths.Create(paths.DataRoot), new WallpaperRepository(AppPaths.Create(paths.DataRoot)));
            secondLibrary.Initialize();
            var secondService = new OfficialContentService(AppPaths.Create(paths.DataRoot), secondLibrary);
            InstalledPackRecord reloaded = secondService.GetInstalledRecord(pack.Id);
            Check(reloaded != null && reloaded.Version == "1.0.0" && reloaded.Assets.Count == 2, "installed pack state survives service restart");

            OfficialInstallResult second = service.InstallPackAsync(pack, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult();
            Check(second.UsedCachedPackage && second.ImportedCount == 0 && second.DuplicateCount == 2 && !second.Updated,
                "reinstalling same version uses cache and skips existing wallpapers");
            Check(library.Wallpapers.Count == 2, "reinstall does not duplicate library items");

            WallpaperItem removed = library.Wallpapers[0];
            library.DeleteWallpaper(removed);
            Check(!service.IsPackInstalled(pack), "missing pack asset is detected after manual deletion");
            OfficialInstallResult repaired = service.InstallPackAsync(pack, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult();
            Check(repaired.UsedCachedPackage && repaired.ImportedCount == 1 && repaired.DuplicateCount == 1 && service.IsPackInstalled(pack),
                "cached package can restore a deleted asset without network");
            Check(library.Wallpapers.Count == 2 && record.Assets.Count == 2, "repaired pack is complete again");
        }

        private static void RunHttpUpdateTests(string dataDir, string fixtureRoot)
        {
            AppPaths paths = AppPaths.Create(Path.Combine(dataDir, "http-data"));
            paths.EnsureCreated();
            var library = new LibraryService(paths, new WallpaperRepository(paths));
            library.Initialize();
            var service = new OfficialContentService(paths, library);
            string feedRoot = Path.Combine(fixtureRoot, "http-feed");
            byte[] firstPng = CreateImageBytes(".png", Color.FromArgb(40, 70, 130));
            byte[] secondJpg = CreateImageBytes(".jpg", Color.FromArgb(72, 150, 100));
            OfficialPack version1 = BuildPack(feedRoot, "motion-demo", "动态演示", "1.0.0",
                new AssetSpec("first.png", "第一张", firstPng));
            WriteFeed(feedRoot, new[] { version1 }, "0.5.0");

            LocalHttpServer server = new LocalHttpServer(feedRoot);
            string feedUrl = server.BaseUrl + "/feed.json";
            try
            {
                OfficialCheckResult firstCheck = service.CheckForUpdatesAsync(feedUrl, CancellationToken.None).GetAwaiter().GetResult();
                Check(!firstCheck.UsedCache && firstCheck.Feed.Packs[0].PackageUrl.StartsWith(server.BaseUrl, StringComparison.OrdinalIgnoreCase),
                    "HTTP feed downloads and resolves package URLs");
                Check(firstCheck.Feed.App.LatestVersion == "0.5.0"
                    && OfficialFeedValidator.IsNewerVersion(firstCheck.Feed.App.LatestVersion, "0.4.0")
                    && firstCheck.Feed.App.DownloadPageUrl.StartsWith(server.BaseUrl, StringComparison.OrdinalIgnoreCase),
                    "app update check reads latest version, notes target and download page");
                string httpCover = service.EnsureCoverAsync(firstCheck.Feed.Packs[0], CancellationToken.None).GetAwaiter().GetResult();
                Check(!string.IsNullOrEmpty(httpCover) && File.Exists(httpCover), "cover cache is populated over HTTP");

                OfficialInstallResult installed1 = service.InstallPackAsync(firstCheck.Feed.Packs[0], new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult();
                Check(installed1.ImportedCount == 1 && !installed1.UsedCachedPackage && !installed1.Updated, "HTTP package downloads, verifies and imports");
                Check(library.Wallpapers.Count == 1 && service.GetInstalledRecord("motion-demo").Version == "1.0.0", "first HTTP pack version is recorded");

                OfficialPack version2 = BuildPack(feedRoot, "motion-demo", "动态演示", "1.1.0",
                    new AssetSpec("first.png", "第一张", firstPng),
                    new AssetSpec("second.jpg", "第二张", secondJpg));
                WriteFeed(feedRoot, new[] { version2 }, "0.5.0");
                OfficialCheckResult secondCheck = service.CheckForUpdatesAsync(feedUrl, CancellationToken.None).GetAwaiter().GetResult();
                OfficialPack update = secondCheck.Feed.Packs[0];
                Check(update.Version == "1.1.0" && service.HasUpdate(update), "newer pack version is detected as an update");
                OfficialInstallResult updated = service.InstallPackAsync(update, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult();
                Check(updated.Updated && updated.ImportedCount == 1 && updated.DuplicateCount == 1 && !updated.UsedCachedPackage,
                    "pack update imports new items and skips unchanged items");
                InstalledPackRecord record = service.GetInstalledRecord("motion-demo");
                Check(library.Wallpapers.Count == 2 && record.Version == "1.1.0" && record.Assets.Count == 2 && service.IsPackInstalled(update),
                    "update adds new asset, keeps prior library item and records new version");
                Check(library.Wallpapers.Any(w => w.Title == "第一张") && library.Wallpapers.Any(w => w.Title == "第二张"),
                    "library keeps both items from old and new versions");

                server.Dispose();
                OfficialCheckResult offlineCheck = service.CheckForUpdatesAsync(feedUrl, CancellationToken.None).GetAwaiter().GetResult();
                Check(offlineCheck.UsedCache && !string.IsNullOrEmpty(offlineCheck.Warning) && offlineCheck.Feed.Packs[0].Version == "1.1.0",
                    "offline check falls back to validated cached catalog");
                OfficialPack cachedPack = offlineCheck.Feed.Packs[0];
                OfficialInstallResult offlineInstall = service.InstallPackAsync(cachedPack, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult();
                Check(offlineInstall.UsedCachedPackage && offlineInstall.ImportedCount == 0 && offlineInstall.DuplicateCount == 2 && !offlineInstall.Updated,
                    "verified package cache installs without network and without state change");
                Check(service.GetInstalledRecord("motion-demo").Version == "1.1.0", "offline cached install keeps latest installed version");
            }
            finally
            {
                server.Dispose();
            }
        }

        private static void RunIntegrityTests(string dataDir, string fixtureRoot)
        {
            AppPaths paths = AppPaths.Create(Path.Combine(dataDir, "bad-data"));
            paths.EnsureCreated();
            var library = new LibraryService(paths, new WallpaperRepository(paths));
            library.Initialize();
            var service = new OfficialContentService(paths, library);
            byte[] validPng = CreateImageBytes(".png", Color.FromArgb(115, 70, 160));

            string outerRoot = Path.Combine(fixtureRoot, "bad-outer");
            OfficialPack outerPack = BuildPack(outerRoot, "outer-hash-pack", "外层哈希测试", "1.0.0",
                new AssetSpec("outer.png", "外层", validPng));
            OfficialPack wrongOuter = ClonePack(outerPack);
            wrongOuter.PackageSha256 = new string('0', 64);
            string outerFeed = WriteFeed(outerRoot, new[] { wrongOuter }, "0.4.0");
            OfficialPack listed = service.CheckForUpdatesAsync(outerFeed, CancellationToken.None).GetAwaiter().GetResult().Feed.Packs[0];
            InvalidDataException outerError = ExpectException<InvalidDataException>(
                () => service.InstallPackAsync(listed, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult(),
                "package with wrong outer SHA-256 is rejected");
            Check(outerError != null && outerError.Message.Contains("SHA-256"), "outer hash rejection explains SHA-256 failure");
            Check(library.Wallpapers.Count == 0 && service.GetInstalledRecord(listed.Id) == null && !File.Exists(service.GetPackageCachePath(listed)),
                "outer hash failure leaves library, state and cache unchanged");
            Check(Directory.GetDirectories(paths.OfficialStagingDirectory).Length == 0, "outer hash failure leaves no staging files");

            string childRoot = Path.Combine(fixtureRoot, "bad-child");
            OfficialPack childPack = BuildPack(childRoot, "child-hash-pack", "子文件哈希测试", "1.0.0",
                new AssetSpec("child.png", "子文件", validPng));
            byte[] tampered = (byte[])validPng.Clone();
            tampered[tampered.Length - 1] ^= 0xFF;
            WriteCustomPackage(childRoot, childPack, new Dictionary<string, byte[]> { { "child.png", tampered } });
            string childFeed = WriteFeed(childRoot, new[] { childPack }, "0.4.0");
            OfficialPack childListed = service.CheckForUpdatesAsync(childFeed, CancellationToken.None).GetAwaiter().GetResult().Feed.Packs[0];
            InvalidDataException childError = ExpectException<InvalidDataException>(
                () => service.InstallPackAsync(childListed, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult(),
                "package with a mismatched child file SHA-256 is rejected");
            Check(childError != null && childError.Message.Contains("SHA-256"), "child hash rejection names the failing file check");
            Check(library.Wallpapers.Count == 0 && service.GetInstalledRecord(childListed.Id) == null, "child hash failure does not import or record the pack");
            Check(Directory.GetDirectories(paths.OfficialStagingDirectory).Length == 0, "child hash failure leaves no staging files");

            string extraRoot = Path.Combine(fixtureRoot, "bad-extra");
            OfficialPack extraPack = BuildPack(extraRoot, "extra-entry-pack", "未声明文件测试", "1.0.0",
                new AssetSpec("extra.png", "正常文件", validPng));
            WriteCustomPackage(extraRoot, extraPack, new Dictionary<string, byte[]>
            {
                { "extra.png", validPng },
                { "unexpected.txt", Encoding.UTF8.GetBytes("not declared by manifest") }
            });
            string extraFeed = WriteFeed(extraRoot, new[] { extraPack }, "0.4.0");
            OfficialPack extraListed = service.CheckForUpdatesAsync(extraFeed, CancellationToken.None).GetAwaiter().GetResult().Feed.Packs[0];
            InvalidDataException extraError = ExpectException<InvalidDataException>(
                () => service.InstallPackAsync(extraListed, new RecordingProgress(), CancellationToken.None).GetAwaiter().GetResult(),
                "package with an undeclared extra entry is rejected");
            Check(extraError != null && extraError.Message.Contains("未在清单中声明"), "extra entry rejection explains the unsafe archive");
            Check(library.Wallpapers.Count == 0 && service.GetInstalledRecord(extraListed.Id) == null, "extra entry failure leaves library and state unchanged");

            string coverRoot = Path.Combine(fixtureRoot, "bad-cover");
            OfficialPack coverPack = BuildPack(coverRoot, "cover-hash-pack", "封面哈希测试", "1.0.0",
                new AssetSpec("cover.png", "封面", validPng));
            OfficialPack wrongCover = ClonePack(coverPack);
            wrongCover.CoverSha256 = new string('f', 64);
            string coverFeed = WriteFeed(coverRoot, new[] { wrongCover }, "0.4.0");
            OfficialPack coverListed = service.CheckForUpdatesAsync(coverFeed, CancellationToken.None).GetAwaiter().GetResult().Feed.Packs[0];
            InvalidDataException coverError = ExpectException<InvalidDataException>(
                () => service.EnsureCoverAsync(coverListed, CancellationToken.None).GetAwaiter().GetResult(),
                "cover image with wrong SHA-256 is rejected");
            Check(coverError != null && service.GetCachedCoverPath(coverListed) == null, "rejected cover is not cached");
        }

        private static void RunAtomicImportTest(string dataDir, string fixtureRoot)
        {
            AppPaths paths = AppPaths.Create(Path.Combine(dataDir, "atomic-data"));
            paths.EnsureCreated();
            var library = new LibraryService(paths, new WallpaperRepository(paths));
            library.Initialize();
            var service = new OfficialContentService(paths, library);
            string feedRoot = Path.Combine(fixtureRoot, "atomic-feed");
            byte[] validPng = CreateImageBytes(".png", Color.FromArgb(90, 160, 170));
            byte[] corrupt = Encoding.UTF8.GetBytes("this is not a PNG image");
            OfficialPack pack = BuildPack(feedRoot, "atomic-pack", "原子导入测试", "1.0.0",
                new AssetSpec("good.png", "有效素材", validPng),
                new AssetSpec("bad.png", "损坏素材", corrupt));
            string feedPath = WriteFeed(feedRoot, new[] { pack }, "0.4.0");
            OfficialPack listed = service.CheckForUpdatesAsync(feedPath, CancellationToken.None).GetAwaiter().GetResult().Feed.Packs[0];
            var progress = new RecordingProgress();
            InvalidOperationException error = ExpectException<InvalidOperationException>(
                () => service.InstallPackAsync(listed, progress, CancellationToken.None).GetAwaiter().GetResult(),
                "pack whose media fails metadata import is rejected");
            Check(error != null && error.Message.Contains("导入失败"), "media import failure explains that the pack was not kept");
            Check(library.Wallpapers.Count == 0, "newly imported valid item is rolled back when a sibling file fails");
            Check(service.GetInstalledRecord(listed.Id) == null && !File.Exists(paths.OfficialInstalledStatePath),
                "failed atomic import records neither install state nor installed pack file");
            Check(progress.Values.Count == 0 || progress.Values[progress.Values.Count - 1].Percent < 100,
                "failed import never reports 100% completion");
            Check(Directory.GetDirectories(paths.OfficialStagingDirectory).Length == 0, "failed import cleans staging");
            Check(service.HasUsableCachedPackage(listed), "verified package remains cached for diagnosis; it is not marked installed");
        }

        private static void ValidateBundledFeed(string feedDirectory)
        {
            string feedPath = Path.Combine(feedDirectory, "feed.json");
            Check(File.Exists(feedPath), "bundled feed.json exists");
            if (!File.Exists(feedPath)) return;
            OfficialFeed feed = OfficialFeedValidator.ParseFeed(
                File.ReadAllText(feedPath, Encoding.UTF8),
                OfficialFeedValidator.NormalizeFeedUri(feedPath));
            Check(feed.Packs.Count == 3 && feed.Packs.Sum(p => p.Items.Count) == 7,
                "bundled feed exposes 3 packs and 7 wallpapers");
            Check(feed.App.LatestVersion == "1.0.0" && !OfficialFeedValidator.IsNewerVersion(feed.App.LatestVersion, "1.0.0"),
                "bundled feed app version matches the LiveWall 1.0.0 release build");
            string downloadPage = new Uri(feed.App.DownloadPageUrl).LocalPath;
            Check(File.Exists(downloadPage), "bundled feed download page file exists");
            foreach (OfficialPack pack in feed.Packs)
            {
                string packagePath = new Uri(pack.PackageUrl).LocalPath;
                string coverPath = new Uri(pack.CoverUrl).LocalPath;
                Check(File.Exists(packagePath)
                    && new FileInfo(packagePath).Length == pack.PackageSize
                    && string.Equals(OfficialHash.ComputeFileSha256(packagePath), pack.PackageSha256, StringComparison.OrdinalIgnoreCase),
                    "bundled package matches size and SHA-256: " + pack.Id);
                Check(File.Exists(coverPath)
                    && string.Equals(OfficialHash.ComputeFileSha256(coverPath), pack.CoverSha256, StringComparison.OrdinalIgnoreCase),
                    "bundled cover matches SHA-256: " + pack.Id);
                using (ZipArchive archive = ZipFile.OpenRead(packagePath))
                {
                    Check(archive.Entries.Count == pack.Items.Count + 1 && archive.GetEntry("pack.json") != null,
                        "bundled archive contains pack.json and declared items only: " + pack.Id);
                }
            }
            OfficialPack bunny = feed.Packs.FirstOrDefault(p => p.Id == "open-animation-bunny");
            Check(bunny != null && bunny.License == "CC-BY-3.0" && bunny.Source.Contains("Blender Foundation"),
                "bundled open-animation pack records CC BY 3.0 attribution");
            OfficialPack motion = feed.Packs.FirstOrDefault(p => p.Id == "originals-motion");
            OfficialPack horizons = feed.Packs.FirstOrDefault(p => p.Id == "originals-horizons");
            Check(motion != null && horizons != null && horizons.License == "CC0-1.0"
                && horizons.Items.All(i => i.License == "CC0-1.0")
                && motion.Items.Any(i => i.File.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)),
                "bundled original packs record CC0 and include animated GIF content");
        }

        private static OfficialFeed MakeFeed(OfficialPack pack, string latestVersion)
        {
            return new OfficialFeed
            {
                SchemaVersion = 1,
                GeneratedAt = DateTime.UtcNow.ToString("o"),
                Packs = new List<OfficialPack> { pack },
                App = new OfficialAppUpdate
                {
                    LatestVersion = latestVersion,
                    DownloadPageUrl = "release.html",
                    PublishedAt = "2027-01-01",
                    ReleaseNotes = "第 4 阶段测试更新说明。"
                }
            };
        }

        private static string WriteFeed(string feedRoot, IEnumerable<OfficialPack> packs, string latestVersion)
        {
            Directory.CreateDirectory(feedRoot);
            OfficialFeed feed = MakeFeed(ClonePack(packs.First()), latestVersion);
            feed.Packs = packs.Select(ClonePack).ToList();
            string feedPath = Path.Combine(feedRoot, "feed.json");
            File.WriteAllText(feedPath, SerializeJson(feed), Utf8NoBom);
            File.WriteAllText(Path.Combine(feedRoot, "release.html"),
                "<!doctype html><html lang=\"zh-CN\"><meta charset=\"utf-8\"><title>LiveWall 发布页（测试）</title><h1>LiveWall 测试发布页</h1></html>",
                Utf8NoBom);
            return feedPath;
        }

        private static OfficialPack BuildPack(string feedRoot, string id, string name, string version, params AssetSpec[] assets)
        {
            const string license = "CC0-1.0";
            const string source = "LiveWall 原创测试素材";
            var items = assets.Select(asset => new OfficialPackItem
            {
                Title = asset.Title,
                File = asset.File,
                Size = asset.Bytes.Length,
                Sha256 = OfficialHash.ComputeBytesSha256(asset.Bytes),
                License = license,
                Source = source
            }).ToList();
            var pack = new OfficialPack
            {
                Id = id,
                Name = name,
                Version = version,
                Description = "第 4 阶段测试壁纸包，包含 " + assets.Length + " 个原创测试素材。",
                License = license,
                Source = source,
                Items = items,
                PackageUrl = "packs/" + id + "-" + version + ".zip",
                CoverUrl = "covers/" + id + ".jpg"
            };
            string coverPath = Path.Combine(feedRoot, "covers", id + ".jpg");
            Directory.CreateDirectory(Path.GetDirectoryName(coverPath));
            byte[] cover = CreateImageBytes(".jpg", Color.FromArgb(42, 86, 132), 160, 90);
            File.WriteAllBytes(coverPath, cover);
            pack.CoverSha256 = OfficialHash.ComputeBytesSha256(cover);
            WritePackageZip(Path.Combine(feedRoot, pack.PackageUrl.Replace('/', Path.DirectorySeparatorChar)), pack,
                assets.ToDictionary(asset => asset.File, asset => asset.Bytes, StringComparer.OrdinalIgnoreCase));
            string zipPath = Path.Combine(feedRoot, pack.PackageUrl.Replace('/', Path.DirectorySeparatorChar));
            pack.PackageSize = new FileInfo(zipPath).Length;
            pack.PackageSha256 = OfficialHash.ComputeFileSha256(zipPath);
            return pack;
        }

        private static void WriteCustomPackage(string feedRoot, OfficialPack listing, Dictionary<string, byte[]> files)
        {
            string zipPath = Path.Combine(feedRoot, listing.PackageUrl.Replace('/', Path.DirectorySeparatorChar));
            WritePackageZip(zipPath, listing, files);
            listing.PackageSize = new FileInfo(zipPath).Length;
            listing.PackageSha256 = OfficialHash.ComputeFileSha256(zipPath);
        }

        private static void WritePackageZip(string zipPath, OfficialPack listing, Dictionary<string, byte[]> files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(zipPath));
            var manifest = new OfficialPackManifest
            {
                SchemaVersion = 1,
                Id = listing.Id,
                Name = listing.Name,
                Version = listing.Version,
                Description = listing.Description,
                License = listing.License,
                Source = listing.Source,
                Items = listing.Items.Select(CloneItem).ToList()
            };
            using (var stream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                WriteZipEntry(archive, "pack.json", Utf8NoBom.GetBytes(SerializeJson(manifest)));
                foreach (KeyValuePair<string, byte[]> pair in files)
                {
                    WriteZipEntry(archive, pair.Key, pair.Value);
                }
            }
        }

        private static void WriteZipEntry(ZipArchive archive, string name, byte[] bytes)
        {
            ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);
            using (Stream stream = entry.Open()) stream.Write(bytes, 0, bytes.Length);
        }

        private static OfficialPack ClonePack(OfficialPack source)
        {
            return new OfficialPack
            {
                Id = source.Id,
                Name = source.Name,
                Version = source.Version,
                Description = source.Description,
                License = source.License,
                Source = source.Source,
                Items = (source.Items ?? new List<OfficialPackItem>()).Select(CloneItem).ToList(),
                PackageUrl = source.PackageUrl,
                PackageSize = source.PackageSize,
                PackageSha256 = source.PackageSha256,
                CoverUrl = source.CoverUrl,
                CoverSha256 = source.CoverSha256
            };
        }

        private static OfficialPackItem CloneItem(OfficialPackItem source)
        {
            return new OfficialPackItem
            {
                Title = source.Title,
                File = source.File,
                Size = source.Size,
                Sha256 = source.Sha256,
                License = source.License,
                Source = source.Source
            };
        }

        private static byte[] CreateImageBytes(string extension, Color color, int width = 320, int height = 180)
        {
            using (var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                using (var brush = new SolidBrush(color))
                using (var accent = new SolidBrush(Color.FromArgb(240, 240, 245)))
                {
                    graphics.Clear(color);
                    graphics.FillEllipse(accent, width / 4, height / 5, width / 3, height / 2);
                }
                using (var memory = new MemoryStream())
                {
                    bitmap.Save(memory, extension == ".png" ? ImageFormat.Png : ImageFormat.Jpeg);
                    return memory.ToArray();
                }
            }
        }

        private static string SerializeJson<T>(T value)
        {
            var serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(T));
            using (var memory = new MemoryStream())
            {
                serializer.WriteObject(memory, value);
                return Utf8NoBom.GetString(memory.ToArray());
            }
        }

        private static void Check(bool condition, string label)
        {
            _checks++;
            if (condition)
            {
                Console.WriteLine("PASS  " + label);
            }
            else
            {
                _failures++;
                Console.WriteLine("FAIL  " + label);
            }
        }

        private static void ExpectInvalid(Action action, string label)
        {
            ExpectException<InvalidDataException>(action, label);
        }

        private static TException ExpectException<TException>(Action action, string label) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                Check(true, label + " [" + ex.Message + "]");
                return ex;
            }
            catch (Exception ex)
            {
                Check(false, label + " (expected " + typeof(TException).Name + ", got " + ex.GetType().Name + ": " + ex.Message + ")");
                return null;
            }
            Check(false, label + " (no exception was thrown)");
            return null;
        }

        private sealed class AssetSpec
        {
            public AssetSpec(string file, string title, byte[] bytes)
            {
                File = file;
                Title = title;
                Bytes = bytes;
            }

            public string File { get; private set; }
            public string Title { get; private set; }
            public byte[] Bytes { get; private set; }
        }

        private sealed class RecordingProgress : IProgress<OfficialProgress>
        {
            public List<OfficialProgress> Values { get; private set; } = new List<OfficialProgress>();

            public void Report(OfficialProgress value)
            {
                if (value != null) Values.Add(value);
            }
        }
    }
}
