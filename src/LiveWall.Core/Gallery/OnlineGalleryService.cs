using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LiveWall.Core.Models;
using LiveWall.Core.Official;
using LiveWall.Core.Services;

namespace LiveWall.Core.Gallery
{
    /// <summary>
    /// Loads the static online-gallery manifest and downloads individual images on demand.
    /// Downloaded images are SHA-256 verified, cached locally and imported through the same
    /// all-or-nothing official-pack import path as bundled official content.
    /// </summary>
    public sealed class OnlineGalleryService
    {
        private readonly AppPaths _paths;
        private readonly LibraryService _library;
        private readonly OfficialDownloadClient _client = new OfficialDownloadClient();

        public OnlineGalleryService(AppPaths paths, LibraryService library)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            if (library == null) throw new ArgumentNullException("library");
            _paths = paths;
            _library = library;
        }

        public string CacheDirectory
        {
            get { return Path.Combine(_paths.DataRoot, "GalleryCache"); }
        }

        public async Task<OnlineGalleryCatalog> LoadCatalogAsync(Uri catalogUri, CancellationToken cancellationToken)
        {
            if (catalogUri == null) throw new ArgumentNullException("catalogUri");
            string json = await _client.ReadStringAsync(
                catalogUri,
                OnlineGalleryValidator.MaxCatalogBytes,
                TimeSpan.FromSeconds(25),
                cancellationToken).ConfigureAwait(false);
            OnlineGalleryCatalog catalog = OnlineGalleryValidator.ParseCatalog(json, catalogUri);
            AppLog.Info("Online gallery catalog loaded. Items: " + catalog.Items.Count + "; source: " + catalogUri.AbsoluteUri);
            return catalog;
        }

        public WallpaperItem FindInLibrary(OnlineGalleryItem item)
        {
            if (item == null) return null;
            return _library.Wallpapers.FirstOrDefault(w =>
                string.Equals(w.Sha256, item.ImageSha256, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<WallpaperItem> DownloadAndImportAsync(
            OnlineGalleryItem item,
            Action<long, long> progress,
            CancellationToken cancellationToken)
        {
            if (item == null) throw new ArgumentNullException("item");
            WallpaperItem existing = FindInLibrary(item);
            if (existing != null) return existing;

            Directory.CreateDirectory(CacheDirectory);
            string extension = Path.GetExtension(item.ImageUri.IsFile ? item.ImageUri.LocalPath : item.ImageUri.AbsolutePath).ToLowerInvariant();
            string cachePath = Path.Combine(CacheDirectory, item.ImageSha256 + extension);
            if (!IsVerifiedCacheFile(cachePath, item))
            {
                string temporary = cachePath + ".part";
                try
                {
                    await _client.DownloadToFileAsync(
                        item.ImageUri,
                        temporary,
                        item.ImageSize,
                        OnlineGalleryValidator.MaxImageBytes,
                        progress,
                        TimeSpan.FromMinutes(5),
                        cancellationToken);
                    var info = new FileInfo(temporary);
                    if (info.Length != item.ImageSize || !string.Equals(OfficialHash.ComputeFileSha256(temporary), item.ImageSha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("下载的壁纸未通过大小或 SHA-256 校验：" + item.Title);
                    }
                    if (File.Exists(cachePath)) File.Delete(cachePath);
                    File.Move(temporary, cachePath);
                    AppLog.Info("Online gallery image downloaded and verified: " + item.Id + " (" + info.Length + " bytes)");
                }
                finally
                {
                    try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
                }
            }

            ImportResult result = _library.ImportOfficialPackFiles(
                "在线图库",
                new List<OfficialPackImportFile> { new OfficialPackImportFile { FilePath = cachePath, Title = item.Title } });
            if (result.FailureCount > 0)
            {
                string reason = result.Failures.Count > 0 ? result.Failures[0].Reason : "未知导入错误";
                throw new InvalidOperationException("壁纸导入失败：" + reason);
            }
            WallpaperItem imported = result.ImportedCount > 0 ? result.Imported[0] : FindInLibrary(item);
            if (imported == null) throw new InvalidOperationException("壁纸已下载，但未能加入壁纸库。");
            AppLog.Info("Online gallery wallpaper added to library: '" + item.Title + "' (" + item.Id + ")");
            return imported;
        }

        private static bool IsVerifiedCacheFile(string path, OnlineGalleryItem item)
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists
                    && info.Length == item.ImageSize
                    && string.Equals(OfficialHash.ComputeFileSha256(path), item.ImageSha256, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
