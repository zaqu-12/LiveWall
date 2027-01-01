using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace LiveWall.Core.Gallery
{
    /// <summary>
    /// Validates the static online-gallery manifest before thumbnails or full images are used.
    /// The manifest is untrusted input: ids, sizes, hashes, URLs and extensions are checked.
    /// </summary>
    public static class OnlineGalleryValidator
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxCatalogBytes = 512 * 1024;
        public const int MaxItems = 200;
        public const long MaxImageBytes = 25L * 1024 * 1024;

        private static readonly Regex ItemIdPattern = new Regex("^[a-z0-9](?:[a-z0-9-]{0,62}[a-z0-9])?$", RegexOptions.CultureInvariant);
        private static readonly Regex Sha256Pattern = new Regex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant);
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png" };

        public static OnlineGalleryCatalog ParseCatalog(string json, Uri catalogUri)
        {
            if (catalogUri == null) throw new ArgumentNullException("catalogUri");
            EnsureSupportedScheme(catalogUri);
            string text = (json ?? string.Empty).TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("在线图库目录为空。");
            OnlineGalleryCatalog catalog;
            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text)))
                {
                    var serializer = new DataContractJsonSerializer(typeof(OnlineGalleryCatalog));
                    catalog = serializer.ReadObject(stream) as OnlineGalleryCatalog;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("在线图库目录不是有效的 JSON：" + ex.Message, ex);
            }
            return ValidateCatalog(catalog, catalogUri);
        }

        public static OnlineGalleryCatalog ValidateCatalog(OnlineGalleryCatalog catalog, Uri catalogUri)
        {
            if (catalog == null) throw new InvalidDataException("在线图库目录内容缺失。");
            if (catalog.SchemaVersion != CurrentSchemaVersion)
            {
                throw new InvalidDataException("不支持的在线图库目录版本：" + catalog.SchemaVersion + "。");
            }
            if (!string.IsNullOrWhiteSpace(catalog.GeneratedAt) && catalog.GeneratedAt.Length > 80)
            {
                throw new InvalidDataException("在线图库目录的生成时间过长。");
            }
            catalog.GeneratedAt = (catalog.GeneratedAt ?? string.Empty).Trim();
            if (catalog.Items == null) catalog.Items = new List<OnlineGalleryItem>();
            if (catalog.Items.Count == 0) throw new InvalidDataException("在线图库目录中没有壁纸。");
            if (catalog.Items.Count > MaxItems) throw new InvalidDataException("在线图库目录中的壁纸数量过多。");

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (OnlineGalleryItem item in catalog.Items)
            {
                if (item == null) throw new InvalidDataException("在线图库目录中存在空的壁纸记录。");
                item.Id = (item.Id ?? string.Empty).Trim();
                item.Title = (item.Title ?? string.Empty).Trim();
                item.Description = (item.Description ?? string.Empty).Trim();
                item.ImageUrl = (item.ImageUrl ?? string.Empty).Trim();
                item.ThumbUrl = (item.ThumbUrl ?? string.Empty).Trim();
                item.ImageSha256 = (item.ImageSha256 ?? string.Empty).Trim().ToLowerInvariant();
                item.License = (item.License ?? string.Empty).Trim();
                item.Source = (item.Source ?? string.Empty).Trim();
                item.Author = (item.Author ?? string.Empty).Trim();
                if (item.Id.Length == 0 || item.Id.Length > 64 || !ItemIdPattern.IsMatch(item.Id) || !ids.Add(item.Id))
                {
                    throw new InvalidDataException("在线图库条目标识无效或重复：" + (item.Id ?? string.Empty));
                }
                if (item.Title.Length == 0 || item.Title.Length > 80) throw new InvalidDataException("在线图库条目标题长度无效：" + item.Id);
                if (item.Description.Length > 500) throw new InvalidDataException("在线图库条目说明过长：" + item.Id);
                if (item.License.Length == 0 || item.License.Length > 80) throw new InvalidDataException("在线图库条目缺少有效的许可证：" + item.Id);
                if (item.Source.Length == 0 || item.Source.Length > 200) throw new InvalidDataException("在线图库条目缺少有效的来源：" + item.Id);
                if (item.Author.Length > 200) throw new InvalidDataException("在线图库条目的作者信息过长：" + item.Id);
                if (!Sha256Pattern.IsMatch(item.ImageSha256)) throw new InvalidDataException("在线图库条目的图片 SHA-256 无效：" + item.Id);
                if (item.ImageSize <= 0 || item.ImageSize > MaxImageBytes) throw new InvalidDataException("在线图库条目图片大小超出允许范围：" + item.Id);
                if (item.Width <= 0 || item.Height <= 0 || item.Width > 20000 || item.Height > 20000) throw new InvalidDataException("在线图库条目的图片尺寸无效：" + item.Id);
                item.ImageUri = ResolveAssetUri(catalogUri, item.ImageUrl, "图片", true);
                item.ThumbUri = ResolveAssetUri(catalogUri, item.ThumbUrl, "缩略图", false);
            }
            return catalog;
        }

        public static bool IsSupportedGalleryScheme(string scheme)
        {
            return string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                || string.Equals(scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase);
        }

        private static void EnsureSupportedScheme(Uri uri)
        {
            if (!IsSupportedGalleryScheme(uri.Scheme)) throw new ArgumentException("在线图库只支持 HTTP、HTTPS 或本地文件地址。", "catalogUri");
        }

        private static Uri ResolveAssetUri(Uri catalogUri, string raw, string label, bool image)
        {
            if (string.IsNullOrWhiteSpace(raw)) throw new InvalidDataException("在线图库缺少" + label + "地址。");
            Uri resolved;
            Uri absolute;
            if (Uri.TryCreate(raw, UriKind.Absolute, out absolute) && IsSupportedGalleryScheme(absolute.Scheme)) resolved = absolute;
            else if (!Uri.TryCreate(catalogUri, raw, out resolved)) throw new InvalidDataException("在线图库的" + label + "地址无效。");
            if (!IsSupportedGalleryScheme(resolved.Scheme)) throw new InvalidDataException("在线图库的" + label + "使用了不支持的协议：" + resolved.Scheme);
            bool catalogIsRemote = catalogUri.Scheme == Uri.UriSchemeHttp || catalogUri.Scheme == Uri.UriSchemeHttps;
            if (catalogIsRemote)
            {
                if (resolved.Scheme == Uri.UriSchemeFile) throw new InvalidDataException("在线图库的" + label + "不能指向本机文件。");
                if (!string.Equals(resolved.Host, catalogUri.Host, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(resolved.Scheme, catalogUri.Scheme, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("在线图库的" + label + "必须来自与目录相同的站点。");
                }
            }
            string extension = resolved.IsFile ? Path.GetExtension(resolved.LocalPath) : Path.GetExtension(resolved.AbsolutePath);
            if (image)
            {
                if (!ImageExtensions.Contains((extension ?? string.Empty).ToLowerInvariant()))
                {
                    throw new InvalidDataException("在线图库图片格式无效：" + raw);
                }
            }
            else if (!ImageExtensions.Contains((extension ?? string.Empty).ToLowerInvariant()))
            {
                throw new InvalidDataException("在线图库缩略图格式无效：" + raw);
            }
            return resolved;
        }
    }
}
