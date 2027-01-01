using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LiveWall.Core.Models;
using LiveWall.Core.Services;

namespace LiveWall.Core.Official
{
    /// <summary>
    /// Handles the static official catalog, offline caches, verified package download,
    /// safe extraction and all-or-nothing import into the local library.
    /// </summary>
    public sealed class OfficialContentService
    {
        private readonly AppPaths _paths;
        private readonly LibraryService _library;
        private readonly OfficialDownloadClient _client = new OfficialDownloadClient();
        private readonly Dictionary<string, InstalledPackRecord> _installed =
            new Dictionary<string, InstalledPackRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly object _stateLock = new object();

        public OfficialContentService(AppPaths paths, LibraryService library)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            if (library == null) throw new ArgumentNullException("library");
            _paths = paths;
            _library = library;
            Directory.CreateDirectory(_paths.OfficialDirectory);
            Directory.CreateDirectory(_paths.OfficialPackagesDirectory);
            Directory.CreateDirectory(_paths.OfficialCoversDirectory);
            Directory.CreateDirectory(_paths.OfficialStagingDirectory);
            LoadInstalledState();
        }

        public IReadOnlyList<InstalledPackRecord> InstalledPacks
        {
            get
            {
                lock (_stateLock)
                {
                    return _installed.Values.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
                }
            }
        }

        public InstalledPackRecord GetInstalledRecord(string packId)
        {
            if (string.IsNullOrWhiteSpace(packId)) return null;
            lock (_stateLock)
            {
                InstalledPackRecord record;
                return _installed.TryGetValue(packId, out record) ? record : null;
            }
        }

        public bool IsRecordPresent(InstalledPackRecord record)
        {
            if (record == null || record.Assets == null || record.Assets.Count == 0) return false;
            foreach (InstalledPackAsset asset in record.Assets)
            {
                bool found = _library.Wallpapers.Any(item =>
                    string.Equals(item.Id, asset.WallpaperId, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(item.Sha256, asset.Sha256, StringComparison.OrdinalIgnoreCase));
                if (!found) return false;
            }
            return true;
        }

        public bool IsPackInstalled(OfficialPack pack)
        {
            if (pack == null) return false;
            InstalledPackRecord record = GetInstalledRecord(pack.Id);
            return record != null && string.Equals(record.Version, pack.Version, StringComparison.OrdinalIgnoreCase) && IsRecordPresent(record);
        }

        public bool HasUpdate(OfficialPack pack)
        {
            if (pack == null) return false;
            InstalledPackRecord record = GetInstalledRecord(pack.Id);
            return record != null && OfficialFeedValidator.IsNewerVersion(pack.Version, record.Version);
        }

        public string GetPackageCachePath(OfficialPack pack)
        {
            if (pack == null) throw new ArgumentNullException("pack");
            return Path.Combine(_paths.OfficialPackagesDirectory, pack.Id, pack.Id + "-" + pack.Version + ".zip");
        }

        public bool HasUsableCachedPackage(OfficialPack pack)
        {
            if (pack == null) return false;
            try
            {
                string path = GetPackageCachePath(pack);
                return IsValidPackageFile(path, pack);
            }
            catch
            {
                return false;
            }
        }

        public string GetCachedCoverPath(OfficialPack pack)
        {
            if (pack == null || string.IsNullOrWhiteSpace(pack.CoverUrl)) return null;
            try
            {
                string path = CoverCachePath(pack);
                if (!File.Exists(path)) return null;
                if (new FileInfo(path).Length <= 0 || new FileInfo(path).Length > OfficialFeedValidator.MaxCoverBytes) return null;
                return string.Equals(OfficialHash.ComputeFileSha256(path), pack.CoverSha256, StringComparison.OrdinalIgnoreCase)
                    ? path
                    : null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<string> EnsureCoverAsync(OfficialPack pack, CancellationToken cancellationToken)
        {
            if (pack == null || string.IsNullOrWhiteSpace(pack.CoverUrl)) return null;
            string cached = GetCachedCoverPath(pack);
            if (cached != null) return cached;
            string target = CoverCachePath(pack);
            string temp = target + ".part-" + Guid.NewGuid().ToString("N");
            try
            {
                await _client.DownloadToFileAsync(
                    new Uri(pack.CoverUrl),
                    temp,
                    0,
                    OfficialFeedValidator.MaxCoverBytes,
                    null,
                    TimeSpan.FromSeconds(25),
                    cancellationToken);
                string hash = OfficialHash.ComputeFileSha256(temp);
                if (!string.Equals(hash, pack.CoverSha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("官方精选封面校验失败，已忽略该封面。");
                }
                ReplaceFile(temp, target);
                return target;
            }
            finally
            {
                TryDeleteFile(temp);
            }
        }

        public async Task<OfficialCheckResult> CheckForUpdatesAsync(string feedReference, CancellationToken cancellationToken)
        {
            Uri feedUri = OfficialFeedValidator.NormalizeFeedUri(feedReference);
            Exception failure = null;
            try
            {
                string raw = await _client.ReadStringAsync(
                    feedUri,
                    OfficialFeedValidator.MaxFeedBytes,
                    TimeSpan.FromSeconds(25),
                    cancellationToken);
                OfficialFeed feed = OfficialFeedValidator.ParseFeed(raw, feedUri);
                DateTime now = DateTime.Now;
                try { SaveFeedCache(feedUri, raw, now); }
                catch (Exception ex) { AppLog.Warn("Could not save official feed cache: " + ex.Message); }
                return new OfficialCheckResult
                {
                    Feed = feed,
                    FeedUri = feedUri.AbsoluteUri,
                    CheckedAtLocal = now,
                    UsedCache = false,
                    Warning = null
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException ex)
            {
                failure = new TimeoutException("检查更新超时，请稍后重试。", ex);
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            OfficialFeed cached;
            DateTime cachedAt;
            if (TryLoadCachedFeed(feedUri, out cached, out cachedAt))
            {
                AppLog.Warn("Official feed check failed; using cache. " + FriendlyError(failure));
                return new OfficialCheckResult
                {
                    Feed = cached,
                    FeedUri = feedUri.AbsoluteUri,
                    CheckedAtLocal = cachedAt,
                    UsedCache = true,
                    Warning = "无法读取最新官方目录，已使用缓存：" + FriendlyError(failure)
                };
            }
            throw new InvalidOperationException("无法读取官方精选目录：" + FriendlyError(failure), failure);
        }

        public async Task<OfficialInstallResult> InstallPackAsync(
            OfficialPack pack,
            IProgress<OfficialProgress> progress,
            CancellationToken cancellationToken)
        {
            if (pack == null) throw new ArgumentNullException("pack");
            Report(progress, 0, "准备下载 " + pack.Name + "…");
            string stageDirectory = Path.Combine(_paths.OfficialStagingDirectory, pack.Id + "-" + Guid.NewGuid().ToString("N"));
            try
            {
                PackageAcquisition acquisition = await AcquirePackageAsync(pack, progress, cancellationToken);
                OfficialPackManifest manifest = ExtractAndValidatePackage(acquisition.Path, pack, stageDirectory, progress, cancellationToken);

                Report(progress, 84, "正在导入素材库…");
                var files = manifest.Items.Select(item => new OfficialPackImportFile
                {
                    FilePath = Path.Combine(stageDirectory, item.File),
                    Title = item.Title
                }).ToList();
                var result = _library.ImportOfficialPackFiles(manifest.Name, files);
                if (result.FailureCount > 0)
                {
                    ImportFailure failure = result.Failures[0];
                    throw new InvalidOperationException("壁纸包校验通过，但导入失败：" + failure.FileName + "（" + failure.Reason + "）。未保留任何本次新增素材。");
                }

                InstalledPackRecord previous;
                lock (_stateLock)
                {
                    InstalledPackRecord existing;
                    _installed.TryGetValue(pack.Id, out existing);
                    previous = existing;
                }
                InstalledPackRecord record = null;
                bool updated = false;
                try
                {
                    record = BuildInstalledRecord(pack, manifest);
                    updated = previous != null && OfficialFeedValidator.IsNewerVersion(pack.Version, previous.Version);
                    lock (_stateLock)
                    {
                        _installed[pack.Id] = record;
                    }
                    SaveInstalledState();
                }
                catch
                {
                    lock (_stateLock)
                    {
                        if (previous != null) _installed[pack.Id] = previous;
                        else _installed.Remove(pack.Id);
                    }
                    RollbackImported(result.Imported);
                    throw;
                }

                Report(progress, 100, updated ? "已更新到 " + pack.Version : "已导入 " + result.ImportedCount + " 张壁纸");
                AppLog.Info("Official pack installed: " + pack.Id + " " + pack.Version
                    + "; imported=" + result.ImportedCount + "; duplicates=" + result.DuplicateCount
                    + "; cache=" + acquisition.UsedCache);
                return new OfficialInstallResult
                {
                    Pack = pack,
                    Record = record,
                    ImportedCount = result.ImportedCount,
                    DuplicateCount = result.DuplicateCount,
                    Updated = updated,
                    UsedCachedPackage = acquisition.UsedCache
                };
            }
            finally
            {
                TryDeleteDirectory(stageDirectory);
            }
        }

        private async Task<PackageAcquisition> AcquirePackageAsync(
            OfficialPack pack,
            IProgress<OfficialProgress> progress,
            CancellationToken cancellationToken)
        {
            string target = GetPackageCachePath(pack);
            if (IsValidPackageFile(target, pack))
            {
                Report(progress, 55, "离线缓存校验通过");
                return new PackageAcquisition { Path = target, UsedCache = true };
            }
            if (File.Exists(target))
            {
                AppLog.Warn("Cached official package failed validation and will be replaced: " + pack.Id + " " + pack.Version);
                TryDeleteFile(target);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string temp = target + ".part-" + Guid.NewGuid().ToString("N");
            try
            {
                Report(progress, 1, "正在下载 " + pack.Name + "…");
                try
                {
                    await _client.DownloadToFileAsync(
                        new Uri(pack.PackageUrl),
                        temp,
                        pack.PackageSize,
                        OfficialFeedValidator.MaxPackageBytes,
                        (read, total) =>
                        {
                            double percent = total > 0 ? Math.Min(55, 55.0 * read / total) : 0;
                            Report(progress, percent, "正在下载 " + FormatBytes(read) + " / " + FormatBytes(pack.PackageSize));
                        },
                        TimeSpan.FromMinutes(15),
                        cancellationToken);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new TimeoutException("下载壁纸包超时，请稍后重试。");
                }

                Report(progress, 56, "正在校验 SHA-256…");
                VerifyPackageFile(temp, pack);
                ReplaceFile(temp, target);
                return new PackageAcquisition { Path = target, UsedCache = false };
            }
            catch
            {
                TryDeleteFile(temp);
                throw;
            }
        }

        private OfficialPackManifest ExtractAndValidatePackage(
            string packagePath,
            OfficialPack pack,
            string stageDirectory,
            IProgress<OfficialProgress> progress,
            CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(stageDirectory);
            using (ZipArchive archive = ZipFile.OpenRead(packagePath))
            {
                if (archive.Entries.Count > OfficialFeedValidator.MaxItemsPerPack + 10)
                {
                    throw new InvalidDataException("壁纸包内文件数量异常，已拒绝导入。");
                }
                ZipArchiveEntry manifestEntry = archive.GetEntry("pack.json");
                if (manifestEntry == null || manifestEntry.Length <= 0 || manifestEntry.Length > OfficialFeedValidator.MaxFeedBytes)
                {
                    throw new InvalidDataException("壁纸包缺少有效的 pack.json。");
                }
                string manifestJson;
                using (Stream stream = manifestEntry.Open())
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    manifestJson = reader.ReadToEnd();
                }
                OfficialPackManifest manifest = OfficialFeedValidator.ParsePackManifest(manifestJson, pack.Id);
                ValidateManifestAgainstListing(manifest, pack);

                var expected = new HashSet<string>(manifest.Items.Select(item => item.File), StringComparer.OrdinalIgnoreCase);
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal) || entry.FullName.EndsWith("\\", StringComparison.Ordinal)) continue;
                    if (string.Equals(entry.FullName, "pack.json", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!expected.Contains(entry.FullName))
                    {
                        throw new InvalidDataException("壁纸包包含未在清单中声明的文件：" + entry.FullName + "，已拒绝导入。");
                    }
                }

                string stageFull = Path.GetFullPath(stageDirectory);
                if (!stageFull.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)) stageFull += Path.DirectorySeparatorChar;
                int index = 0;
                foreach (OfficialPackItem item in manifest.Items)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    index++;
                    ZipArchiveEntry entry = archive.GetEntry(item.File);
                    if (entry == null)
                    {
                        throw new InvalidDataException("壁纸包缺少清单中的文件：" + item.File + "。");
                    }
                    if (entry.Length != item.Size)
                    {
                        throw new InvalidDataException("壁纸包内文件大小与清单不一致：" + item.File + "。");
                    }
                    string destination = Path.GetFullPath(Path.Combine(stageDirectory, item.File));
                    if (!destination.StartsWith(stageFull, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("壁纸包内文件路径越界：" + item.File + "。");
                    }
                    using (Stream input = entry.Open())
                    using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        input.CopyTo(output);
                    }
                    var info = new FileInfo(destination);
                    if (info.Length != item.Size)
                    {
                        throw new InvalidDataException("解压后的文件大小与清单不一致：" + item.File + "。");
                    }
                    string hash = OfficialHash.ComputeFileSha256(destination);
                    if (!string.Equals(hash, item.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("壁纸包内文件 SHA-256 校验失败：" + item.File + "。");
                    }
                    double percent = 58 + 24.0 * index / manifest.Items.Count;
                    Report(progress, percent, "正在解压并校验 " + item.Title + "…");
                }
                return manifest;
            }
        }

        private static void ValidateManifestAgainstListing(OfficialPackManifest manifest, OfficialPack pack)
        {
            if (!string.Equals(manifest.Id, pack.Id, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("壁纸包内标识与官方目录不一致。");
            }
            Version manifestVersion;
            Version listingVersion;
            if (!OfficialFeedValidator.TryParseVersion(manifest.Version, out manifestVersion)
                || !OfficialFeedValidator.TryParseVersion(pack.Version, out listingVersion)
                || manifestVersion != listingVersion)
            {
                throw new InvalidDataException("壁纸包内版本与官方目录不一致。");
            }
            if (!string.Equals(manifest.Name, pack.Name, StringComparison.Ordinal)
                || !string.Equals(manifest.Description, pack.Description, StringComparison.Ordinal)
                || !string.Equals(manifest.License, pack.License, StringComparison.Ordinal)
                || !string.Equals(manifest.Source, pack.Source, StringComparison.Ordinal))
            {
                throw new InvalidDataException("壁纸包的名称、说明、许可证或来源与官方目录不一致。");
            }
            if (manifest.Items.Count != pack.Items.Count)
            {
                throw new InvalidDataException("壁纸包内条目数量与官方目录不一致。");
            }
            var listing = pack.Items.ToDictionary(item => item.File, StringComparer.OrdinalIgnoreCase);
            foreach (OfficialPackItem item in manifest.Items)
            {
                OfficialPackItem expected;
                if (!listing.TryGetValue(item.File, out expected)
                    || !string.Equals(item.Title, expected.Title, StringComparison.Ordinal)
                    || item.Size != expected.Size
                    || !string.Equals(item.Sha256, expected.Sha256, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(item.License, expected.License, StringComparison.Ordinal)
                    || !string.Equals(item.Source, expected.Source, StringComparison.Ordinal))
                {
                    throw new InvalidDataException("壁纸包内条目与官方目录不一致：" + item.File + "。");
                }
            }
        }

        private InstalledPackRecord BuildInstalledRecord(OfficialPack pack, OfficialPackManifest manifest)
        {
            var record = new InstalledPackRecord
            {
                PackId = pack.Id,
                Name = pack.Name,
                Version = pack.Version,
                InstalledAtUtc = DateTime.UtcNow.ToString("o"),
                PackageSha256 = pack.PackageSha256
            };
            foreach (OfficialPackItem item in manifest.Items)
            {
                var match = _library.Wallpapers.FirstOrDefault(wallpaper =>
                    string.Equals(wallpaper.Sha256, item.Sha256, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                {
                    throw new InvalidOperationException("导入后的素材库中找不到壁纸包条目：" + item.Title + "。");
                }
                record.Assets.Add(new InstalledPackAsset
                {
                    WallpaperId = match.Id,
                    Title = item.Title,
                    File = item.File,
                    Sha256 = item.Sha256
                });
            }
            return record;
        }

        private void RollbackImported(IEnumerable<LiveWall.Core.Models.WallpaperItem> imported)
        {
            if (imported == null) return;
            foreach (var item in imported.ToList())
            {
                try { _library.DeleteWallpaper(item); }
                catch (Exception ex) { AppLog.Error("Rolling back official pack item '" + item.Title + "' failed", ex); }
            }
        }

        private static void VerifyPackageFile(string path, OfficialPack pack)
        {
            if (!File.Exists(path)) throw new InvalidDataException("壁纸包文件不存在。");
            long length = new FileInfo(path).Length;
            if (length != pack.PackageSize)
            {
                throw new InvalidDataException("壁纸包大小与清单不一致，已拒绝导入。");
            }
            string hash = OfficialHash.ComputeFileSha256(path);
            if (!string.Equals(hash, pack.PackageSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("壁纸包 SHA-256 校验失败，已拒绝导入。");
            }
        }

        private static bool IsValidPackageFile(string path, OfficialPack pack)
        {
            try
            {
                VerifyPackageFile(path, pack);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string CoverCachePath(OfficialPack pack)
        {
            return Path.Combine(_paths.OfficialCoversDirectory, pack.Id + ".jpg");
        }

        private void SaveFeedCache(Uri feedUri, string rawJson, DateTime fetchedAt)
        {
            var envelope = new OfficialFeedCacheEnvelope
            {
                FeedUri = feedUri.AbsoluteUri,
                FetchedAtUtc = fetchedAt.ToUniversalTime().ToString("o"),
                FeedJson = rawJson
            };
            WriteTextAtomically(_paths.OfficialFeedCachePath, SerializeJson(envelope));
        }

        private bool TryLoadCachedFeed(Uri feedUri, out OfficialFeed feed, out DateTime fetchedAt)
        {
            feed = null;
            fetchedAt = DateTime.Now;
            try
            {
                if (!File.Exists(_paths.OfficialFeedCachePath)) return false;
                string text = File.ReadAllText(_paths.OfficialFeedCachePath, Encoding.UTF8);
                var serializer = new DataContractJsonSerializer(typeof(OfficialFeedCacheEnvelope));
                OfficialFeedCacheEnvelope envelope;
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text)))
                {
                    envelope = serializer.ReadObject(stream) as OfficialFeedCacheEnvelope;
                }
                if (envelope == null || string.IsNullOrWhiteSpace(envelope.FeedJson) || string.IsNullOrWhiteSpace(envelope.FeedUri)) return false;
                Uri cachedUri = new Uri(envelope.FeedUri, UriKind.Absolute);
                if (!string.Equals(cachedUri.AbsoluteUri, feedUri.AbsoluteUri, StringComparison.OrdinalIgnoreCase)) return false;
                feed = OfficialFeedValidator.ParseFeed(envelope.FeedJson, cachedUri);
                DateTime parsed;
                if (DateTime.TryParse(envelope.FetchedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out parsed))
                {
                    fetchedAt = parsed.ToLocalTime();
                }
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not load cached official feed: " + ex.Message);
                feed = null;
                return false;
            }
        }

        private void LoadInstalledState()
        {
            try
            {
                if (!File.Exists(_paths.OfficialInstalledStatePath)) return;
                string text = File.ReadAllText(_paths.OfficialInstalledStatePath, Encoding.UTF8);
                var serializer = new DataContractJsonSerializer(typeof(InstalledPackState));
                InstalledPackState state;
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text)))
                {
                    state = serializer.ReadObject(stream) as InstalledPackState;
                }
                if (state == null || state.SchemaVersion != OfficialFeedValidator.CurrentSchemaVersion || state.Packs == null) return;
                foreach (InstalledPackRecord record in state.Packs)
                {
                    if (record == null || string.IsNullOrWhiteSpace(record.PackId) || string.IsNullOrWhiteSpace(record.Version)) continue;
                    if (record.Assets == null) record.Assets = new List<InstalledPackAsset>();
                    _installed[record.PackId] = record;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not load installed official pack state; treating packs as not installed: " + ex.Message);
                _installed.Clear();
            }
        }

        private void SaveInstalledState()
        {
            InstalledPackState snapshot;
            lock (_stateLock)
            {
                snapshot = new InstalledPackState
                {
                    SchemaVersion = OfficialFeedValidator.CurrentSchemaVersion,
                    Packs = _installed.Values.OrderBy(r => r.PackId, StringComparer.OrdinalIgnoreCase).ToList()
                };
            }
            WriteTextAtomically(_paths.OfficialInstalledStatePath, SerializeJson(snapshot));
        }

        private static string SerializeJson<T>(T value)
        {
            using (var memory = new MemoryStream())
            {
                var serializer = new DataContractJsonSerializer(typeof(T));
                serializer.WriteObject(memory, value);
                return Encoding.UTF8.GetString(memory.ToArray());
            }
        }

        private static void WriteTextAtomically(string path, string text)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string temp = path + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(temp, text, new UTF8Encoding(false));
                ReplaceFile(temp, path);
            }
            finally
            {
                TryDeleteFile(temp);
            }
        }

        private static void ReplaceFile(string source, string destination)
        {
            string directory = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            if (!File.Exists(destination))
            {
                File.Move(source, destination);
                return;
            }
            try
            {
                File.Replace(source, destination, null);
            }
            catch (UnauthorizedAccessException)
            {
                // Some sandboxed/redirected directories reject ReplaceFile even though ordinary
                // writes are allowed. Fall back only after ReplaceFile itself was denied.
                File.Delete(destination);
                File.Move(source, destination);
            }
            catch (IOException)
            {
                File.Delete(destination);
                File.Move(source, destination);
            }
        }

        private static void Report(IProgress<OfficialProgress> progress, double percent, string message)
        {
            if (progress != null) progress.Report(new OfficialProgress(percent, message));
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB";
            return (bytes / 1024.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " KB";
        }

        private static string FriendlyError(Exception exception)
        {
            if (exception == null) return "未知错误。";
            if (exception is TimeoutException) return exception.Message;
            if (exception is InvalidDataException) return exception.Message;
            if (exception is FileNotFoundException) return "找不到更新源或壁纸包文件。";
            if (exception is UnauthorizedAccessException) return "没有权限读取或写入更新缓存。";
            if (exception is HttpRequestException) return "网络连接失败，请检查网络或更新源地址。";
            if (exception is IOException) return "读取或写入文件失败：" + exception.Message;
            return exception.Message;
        }

        private static void TryDeleteFile(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not remove official pack staging directory '" + path + "': " + ex.Message);
            }
        }

        private sealed class PackageAcquisition
        {
            public string Path { get; set; }
            public bool UsedCache { get; set; }
        }
    }
}
