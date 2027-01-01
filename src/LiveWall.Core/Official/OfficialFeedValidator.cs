using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using LiveWall.Core.Services;

namespace LiveWall.Core.Official
{
    /// <summary>
    /// Validates static official feeds and pack manifests before any file is downloaded or imported.
    /// The feed and every package are untrusted input; URLs, file names, sizes and hashes are checked.
    /// </summary>
    public static class OfficialFeedValidator
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxFeedBytes = 1024 * 1024;
        public const int MaxCoverBytes = 5 * 1024 * 1024;
        public const long MaxPackageBytes = 256L * 1024 * 1024;
        public const long MaxUncompressedBytes = 512L * 1024 * 1024;
        public const int MaxPacks = 50;
        public const int MaxItemsPerPack = 40;

        private static readonly Regex PackIdPattern = new Regex("^[a-z0-9](?:[a-z0-9-]{0,62}[a-z0-9])?$", RegexOptions.CultureInvariant);
        private static readonly Regex Sha256Pattern = new Regex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant);

        public static OfficialFeed ParseFeed(string json, Uri feedUri)
        {
            if (feedUri == null) throw new ArgumentNullException("feedUri");
            EnsureSupportedFeedUri(feedUri);
            string text = (json ?? string.Empty).TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("官方精选目录为空。");
            OfficialFeed feed = Deserialize<OfficialFeed>(text, "官方精选目录");
            return ValidateFeed(feed, feedUri);
        }

        public static OfficialFeed ValidateFeed(OfficialFeed feed, Uri feedUri)
        {
            if (feed == null) throw new InvalidDataException("官方精选目录内容缺失。");
            if (feed.SchemaVersion != CurrentSchemaVersion)
            {
                throw new InvalidDataException("不支持的官方精选目录版本：" + feed.SchemaVersion + "。");
            }
            if (!string.IsNullOrWhiteSpace(feed.GeneratedAt) && feed.GeneratedAt.Length > 80)
            {
                throw new InvalidDataException("官方精选目录的生成时间过长。");
            }
            feed.GeneratedAt = (feed.GeneratedAt ?? string.Empty).Trim();
            feed.App = ValidateApp(feed.App, feedUri);
            if (feed.Packs == null) feed.Packs = new List<OfficialPack>();
            if (feed.Packs.Count == 0) throw new InvalidDataException("官方精选目录中没有壁纸包。");
            if (feed.Packs.Count > MaxPacks) throw new InvalidDataException("官方精选目录中的壁纸包数量过多。");

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (OfficialPack pack in feed.Packs)
            {
                ValidatePack(pack, feedUri);
                if (!ids.Add(pack.Id)) throw new InvalidDataException("官方精选目录中存在重复的壁纸包标识：" + pack.Id + "。");
            }
            return feed;
        }

        public static OfficialPackManifest ParsePackManifest(string json, string contextName)
        {
            string text = (json ?? string.Empty).TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("壁纸包内的 pack.json 为空。");
            OfficialPackManifest manifest = Deserialize<OfficialPackManifest>(text, "壁纸包清单");
            if (manifest == null) throw new InvalidDataException("壁纸包清单内容缺失。");
            if (manifest.SchemaVersion != CurrentSchemaVersion)
            {
                throw new InvalidDataException("不支持的壁纸包清单版本：" + manifest.SchemaVersion + "。");
            }
            manifest.Id = (manifest.Id ?? string.Empty).Trim();
            manifest.Name = (manifest.Name ?? string.Empty).Trim();
            manifest.Version = (manifest.Version ?? string.Empty).Trim();
            manifest.Description = (manifest.Description ?? string.Empty).Trim();
            manifest.License = (manifest.License ?? string.Empty).Trim();
            manifest.Source = (manifest.Source ?? string.Empty).Trim();
            ValidatePackId(manifest.Id);
            ValidateVersion(manifest.Version, "壁纸包版本");
            if (manifest.Name.Length == 0 || manifest.Name.Length > 80) throw new InvalidDataException("壁纸包名称长度必须在 1—80 个字符之间。");
            if (manifest.Description.Length > 1000) throw new InvalidDataException("壁纸包说明不能超过 1000 个字符。");
            if (manifest.License.Length == 0 || manifest.License.Length > 80) throw new InvalidDataException("壁纸包缺少有效的许可证信息。");
            if (manifest.Source.Length == 0 || manifest.Source.Length > 200) throw new InvalidDataException("壁纸包缺少有效的来源信息。");
            var errors = new List<string>();
            ValidateItems(manifest.Items, "壁纸包 " + contextName, errors);
            if (errors.Count > 0) throw new InvalidDataException(errors[0]);
            return manifest;
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            Version candidateVersion;
            Version currentVersion;
            if (!TryParseVersion(candidate, out candidateVersion)) return false;
            if (!TryParseVersion(current, out currentVersion)) return false;
            return candidateVersion > currentVersion;
        }

        public static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string[] parts = text.Trim().Split('.');
            if (parts.Length < 2 || parts.Length > 4) return false;
            var numbers = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0 || parts[i].Length > 9) return false;
                for (int c = 0; c < parts[i].Length; c++)
                {
                    if (parts[i][c] < '0' || parts[i][c] > '9') return false;
                }
                if (!int.TryParse(parts[i], out numbers[i]) || numbers[i] < 0) return false;
            }
            if (numbers.Length == 2) version = new Version(numbers[0], numbers[1]);
            else if (numbers.Length == 3) version = new Version(numbers[0], numbers[1], numbers[2]);
            else version = new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
            return true;
        }

        public static bool IsSha256(string value)
        {
            return !string.IsNullOrEmpty(value) && Sha256Pattern.IsMatch(value);
        }

        public static Uri NormalizeFeedUri(string feedReference)
        {
            if (string.IsNullOrWhiteSpace(feedReference)) throw new ArgumentException("更新源地址不能为空。", "feedReference");
            string value = feedReference.Trim();
            Uri uri;
            if (Path.IsPathRooted(value) && !value.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            {
                uri = new Uri(Path.GetFullPath(value));
            }
            else if (!Uri.TryCreate(value, UriKind.Absolute, out uri))
            {
                // Relative paths are accepted by the Settings UI and resolved against the current directory.
                uri = new Uri(Path.GetFullPath(value));
            }
            EnsureSupportedFeedUri(uri);
            return uri;
        }

        private static OfficialAppUpdate ValidateApp(OfficialAppUpdate app, Uri feedUri)
        {
            if (app == null) throw new InvalidDataException("官方精选目录缺少程序更新信息。");
            app.LatestVersion = (app.LatestVersion ?? string.Empty).Trim();
            ValidateVersion(app.LatestVersion, "最新程序版本");
            app.DownloadPageUrl = ResolveUrl(feedUri, app.DownloadPageUrl, "程序下载页");
            app.PublishedAt = (app.PublishedAt ?? string.Empty).Trim();
            app.ReleaseNotes = (app.ReleaseNotes ?? string.Empty).Trim();
            if (app.PublishedAt.Length > 40) throw new InvalidDataException("程序版本的发布日期过长。");
            if (app.ReleaseNotes.Length > 6000) throw new InvalidDataException("程序版本的更新说明不能超过 6000 个字符。");
            return app;
        }

        private static void ValidatePack(OfficialPack pack, Uri feedUri)
        {
            if (pack == null) throw new InvalidDataException("官方精选目录中存在空的壁纸包记录。");
            pack.Id = (pack.Id ?? string.Empty).Trim();
            pack.Name = (pack.Name ?? string.Empty).Trim();
            pack.Version = (pack.Version ?? string.Empty).Trim();
            pack.Description = (pack.Description ?? string.Empty).Trim();
            pack.License = (pack.License ?? string.Empty).Trim();
            pack.Source = (pack.Source ?? string.Empty).Trim();
            ValidatePackId(pack.Id);
            if (pack.Name.Length == 0 || pack.Name.Length > 80) throw new InvalidDataException("壁纸包名称长度必须在 1—80 个字符之间。");
            ValidateVersion(pack.Version, "壁纸包 " + pack.Id + " 的版本");
            if (pack.Description.Length > 1000) throw new InvalidDataException("壁纸包说明不能超过 1000 个字符。");
            if (pack.License.Length == 0 || pack.License.Length > 80) throw new InvalidDataException("壁纸包 " + pack.Id + " 缺少有效的许可证信息。");
            if (pack.Source.Length == 0 || pack.Source.Length > 200) throw new InvalidDataException("壁纸包 " + pack.Id + " 缺少有效的来源信息。");

            pack.PackageSize = ValidatePackageSize(pack.PackageSize);
            pack.PackageSha256 = (pack.PackageSha256 ?? string.Empty).Trim().ToLowerInvariant();
            if (!IsSha256(pack.PackageSha256)) throw new InvalidDataException("壁纸包 " + pack.Id + " 的 SHA-256 无效。");
            pack.PackageUrl = ResolveUrl(feedUri, pack.PackageUrl, "壁纸包 " + pack.Id + " 的下载地址");

            bool hasCover = !string.IsNullOrWhiteSpace(pack.CoverUrl) || !string.IsNullOrWhiteSpace(pack.CoverSha256);
            if (hasCover)
            {
                if (string.IsNullOrWhiteSpace(pack.CoverUrl) || string.IsNullOrWhiteSpace(pack.CoverSha256))
                {
                    throw new InvalidDataException("壁纸包 " + pack.Id + " 的封面地址和哈希必须同时提供。");
                }
                pack.CoverUrl = ResolveUrl(feedUri, pack.CoverUrl, "壁纸包 " + pack.Id + " 的封面地址");
                pack.CoverSha256 = pack.CoverSha256.Trim().ToLowerInvariant();
                if (!IsSha256(pack.CoverSha256)) throw new InvalidDataException("壁纸包 " + pack.Id + " 的封面 SHA-256 无效。");
            }
            else
            {
                pack.CoverUrl = string.Empty;
                pack.CoverSha256 = string.Empty;
            }

            var errors = new List<string>();
            long total = ValidateItems(pack.Items, "壁纸包 " + pack.Id, errors);
            if (errors.Count > 0) throw new InvalidDataException(errors[0]);
            if (total > MaxUncompressedBytes) throw new InvalidDataException("壁纸包 " + pack.Id + " 解压后的总大小超过限制。");
        }

        private static long ValidateItems(List<OfficialPackItem> items, string context, List<string> errors)
        {
            if (items == null || items.Count == 0)
            {
                errors.Add(context + " 没有声明壁纸条目。");
                return 0;
            }
            if (items.Count > MaxItemsPerPack)
            {
                errors.Add(context + " 的壁纸条目数量超过限制。");
                return 0;
            }
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                OfficialPackItem item = items[i];
                string prefix = context + " 的第 " + (i + 1) + " 个条目";
                if (item == null)
                {
                    errors.Add(prefix + "为空。");
                    continue;
                }
                item.Title = (item.Title ?? string.Empty).Trim();
                item.File = (item.File ?? string.Empty).Trim();
                item.License = (item.License ?? string.Empty).Trim();
                item.Source = (item.Source ?? string.Empty).Trim();
                item.Sha256 = (item.Sha256 ?? string.Empty).Trim().ToLowerInvariant();
                if (item.Title.Length == 0 || item.Title.Length > 100) errors.Add(prefix + "的标题长度必须在 1—100 个字符之间。");
                if (!IsSafeMediaFileName(item.File)) errors.Add(prefix + "的文件名无效或格式不受支持：" + item.File);
                if (item.Size <= 0) errors.Add(prefix + "的文件大小无效。");
                else if (item.Size > MaxUncompressedBytes) errors.Add(prefix + "的文件大小超过限制。");
                if (!IsSha256(item.Sha256)) errors.Add(prefix + "的 SHA-256 无效。");
                if (item.License.Length == 0 || item.License.Length > 80) errors.Add(prefix + "缺少许可证信息。");
                if (item.Source.Length == 0 || item.Source.Length > 200) errors.Add(prefix + "缺少来源信息。");
                if (!names.Add(item.File)) errors.Add(context + "中存在重复的文件名：" + item.File);
                if (!titles.Add(item.Title)) errors.Add(context + "中存在重复的壁纸条目标题：" + item.Title);
                if (item.Size > 0) total += item.Size;
            }
            if (total > MaxUncompressedBytes) errors.Add(context + "解压后的总大小超过限制。");
            return total;
        }

        private static long ValidatePackageSize(long size)
        {
            if (size <= 0 || size > MaxPackageBytes) throw new InvalidDataException("壁纸包大小必须在 1 字节到 256 MB 之间。");
            return size;
        }

        private static void ValidatePackId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 64 || !PackIdPattern.IsMatch(id))
            {
                throw new InvalidDataException("壁纸包标识无效，只允许小写字母、数字和连字符：" + (id ?? string.Empty));
            }
        }

        private static void ValidateVersion(string version, string label)
        {
            Version parsed;
            if (!TryParseVersion(version, out parsed)) throw new InvalidDataException(label + "无效：" + (version ?? string.Empty));
        }

        private static bool IsSafeMediaFileName(string file)
        {
            if (string.IsNullOrWhiteSpace(file) || file.Length > 160) return false;
            if (file.IndexOfAny(new[] { '/', '\\', ':', '\0' }) >= 0) return false;
            if (file == "." || file == ".." || string.Equals(file, "pack.json", StringComparison.OrdinalIgnoreCase)) return false;
            if (!string.Equals(Path.GetFileName(file), file, StringComparison.Ordinal)) return false;
            return LibraryService.IsSupportedExtension(Path.GetExtension(file));
        }

        private static string ResolveUrl(Uri feedUri, string value, string label)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException(label + "为空。");
            string raw = value.Trim();
            Uri resolved;
            Uri absolute;
            if (Uri.TryCreate(raw, UriKind.Absolute, out absolute) && IsSupportedScheme(absolute.Scheme))
            {
                resolved = absolute;
            }
            else if (!Uri.TryCreate(feedUri, raw, out resolved))
            {
                throw new InvalidDataException(label + "不是有效的地址。");
            }
            if (!IsSupportedScheme(resolved.Scheme)) throw new InvalidDataException(label + "使用了不支持的协议：" + resolved.Scheme);
            bool feedIsRemote = feedUri.Scheme == Uri.UriSchemeHttp || feedUri.Scheme == Uri.UriSchemeHttps;
            if (feedIsRemote && resolved.Scheme == Uri.UriSchemeFile)
            {
                throw new InvalidDataException(label + "不能指向本机文件。");
            }
            return resolved.AbsoluteUri;
        }

        private static void EnsureSupportedFeedUri(Uri feedUri)
        {
            if (!IsSupportedScheme(feedUri.Scheme)) throw new ArgumentException("更新源只支持 HTTP、HTTPS 或本地文件地址。", "feedUri");
        }

        private static bool IsSupportedScheme(string scheme)
        {
            return string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                || string.Equals(scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase);
        }

        private static T Deserialize<T>(string text, string label) where T : class
        {
            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text)))
                {
                    var serializer = new DataContractJsonSerializer(typeof(T));
                    return serializer.ReadObject(stream) as T;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(label + "不是有效的 JSON：" + ex.Message, ex);
            }
        }
    }
}
