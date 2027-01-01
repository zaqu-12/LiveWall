using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using LiveWall.Core.Importing;
using LiveWall.Core.Models;
using LiveWall.Core.Official;

namespace LiveWall.Core.Services
{
    public sealed class LibraryService
    {
        private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".mp4", ".webm" };
        private static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };
        private static readonly HashSet<string> GifExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".gif" };

        private readonly AppPaths _paths;
        private readonly WallpaperRepository _repository;
        private List<WallpaperItem> _wallpapers = new List<WallpaperItem>();

        public LibraryService(AppPaths paths, WallpaperRepository repository)
        {
            _paths = paths;
            _repository = repository;
        }

        public IReadOnlyList<WallpaperItem> Wallpapers { get { return _wallpapers; } }
        public event EventHandler LibraryChanged;
        public event EventHandler PlaylistsChanged;

        public void Initialize()
        {
            _repository.Initialize();
            ReloadWallpapers();
        }

        public static bool IsSupportedExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return false;
            return VideoExtensions.Contains(extension) || ImageExtensions.Contains(extension) || GifExtensions.Contains(extension);
        }

        public string GetWallpaperFilePath(WallpaperItem item)
        {
            if (item == null) throw new ArgumentNullException("item");
            return Path.Combine(_paths.LibraryDirectory, item.StoredFileName);
        }

        public ImportResult ImportPaths(IEnumerable<string> inputPaths)
        {
            var result = new ImportResult();
            var files = new List<string>();
            if (inputPaths != null)
            {
                foreach (string raw in inputPaths)
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string path;
                    try { path = Path.GetFullPath(raw); }
                    catch (Exception ex)
                    {
                        result.Failures.Add(new ImportFailure(raw, "文件路径无效：" + ex.Message));
                        continue;
                    }

                    try
                    {
                        if (Directory.Exists(path))
                        {
                            foreach (string file in Directory.GetFiles(path).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                            {
                                if (IsSupportedExtension(Path.GetExtension(file))) files.Add(file);
                            }
                        }
                        else if (File.Exists(path))
                        {
                            files.Add(path);
                        }
                        else
                        {
                            result.Failures.Add(new ImportFailure(path, "文件不存在。"));
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLog.Warn("Could not enumerate import path '" + path + "': " + ex.Message);
                        result.Failures.Add(new ImportFailure(path, "无法读取文件或文件夹。"));
                    }
                }
            }

            var importedHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string sourceFile in files)
            {
                ImportOne(sourceFile, result, importedHashes);
            }

            if (result.ImportedCount > 0)
            {
                ReloadWallpapers();
                RaiseLibraryChanged();
            }

            return result;
        }

        /// <summary>
        /// Imports the files of a verified official pack with manifest titles and a pack source.
        /// If any file fails, newly imported items are removed so the operation is all-or-nothing.
        /// Existing duplicates are left untouched.
        /// </summary>
        public ImportResult ImportOfficialPackFiles(string packName, IEnumerable<OfficialPackImportFile> files)
        {
            if (files == null) throw new ArgumentNullException("files");
            var result = new ImportResult();
            var importedHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string sourceLabel = "官方精选 · " + (string.IsNullOrWhiteSpace(packName) ? "未命名壁纸包" : packName.Trim());

            foreach (OfficialPackImportFile file in files)
            {
                if (file == null || string.IsNullOrWhiteSpace(file.FilePath))
                {
                    result.Failures.Add(new ImportFailure(file == null ? "(null)" : file.FilePath, "壁纸包内的文件路径为空。"));
                    continue;
                }
                string path;
                try { path = Path.GetFullPath(file.FilePath); }
                catch (Exception ex)
                {
                    result.Failures.Add(new ImportFailure(file.FilePath, "文件路径无效：" + ex.Message));
                    continue;
                }
                if (!File.Exists(path))
                {
                    result.Failures.Add(new ImportFailure(path, "壁纸包解压后的文件不存在。"));
                    continue;
                }
                ImportOne(path, result, importedHashes, file.Title, sourceLabel);
            }

            if (result.FailureCount > 0)
            {
                // Roll back only items created by this call. Files that were already in the library
                // are reported as duplicates and remain exactly as they were before the pack attempt.
                foreach (WallpaperItem item in result.Imported.ToList())
                {
                    try { DeleteWallpaper(item); }
                    catch (Exception ex) { AppLog.Error("Rolling back official pack item '" + item.Title + "' failed", ex); }
                }
                result.Imported.Clear();
                AppLog.Warn("Official pack import rolled back; failures=" + result.FailureCount + ". " + result.Failures[0].Reason);
                return result;
            }

            if (result.ImportedCount > 0)
            {
                ReloadWallpapers();
                RaiseLibraryChanged();
            }
            return result;
        }

        private void ImportOne(
            string sourceFile,
            ImportResult result,
            HashSet<string> importedHashes,
            string titleOverride = null,
            string sourceOverride = null)
        {
            string extension = Path.GetExtension(sourceFile);
            MediaKind kind;
            if (!TryGetKind(extension, out kind))
            {
                result.Failures.Add(new ImportFailure(sourceFile, "不支持的文件类型" + (string.IsNullOrEmpty(extension) ? "。" : "：" + extension.ToLowerInvariant())));
                return;
            }

            string copiedFile = null;
            string thumbnailPath = null;
            try
            {
                string sha256 = ComputeSha256(sourceFile);
                if (_repository.GetWallpaperBySha(sha256) != null || importedHashes.Contains(sha256))
                {
                    result.Duplicates.Add(Path.GetFileName(sourceFile));
                    return;
                }

                Directory.CreateDirectory(_paths.LibraryDirectory);
                Directory.CreateDirectory(_paths.ThumbnailsDirectory);
                string normalizedExtension = extension.ToLowerInvariant();
                string storedFileName = sha256 + normalizedExtension;
                copiedFile = Path.Combine(_paths.LibraryDirectory, storedFileName);
                string thumbnailFileName = sha256 + ".jpg";
                thumbnailPath = Path.Combine(_paths.ThumbnailsDirectory, thumbnailFileName);

                File.Copy(sourceFile, copiedFile, true);
                MediaInfo mediaInfo = MediaMetadataReader.Read(copiedFile, kind, thumbnailPath);

                string title = string.IsNullOrWhiteSpace(titleOverride)
                    ? Path.GetFileNameWithoutExtension(sourceFile)
                    : titleOverride.Trim();
                if (string.IsNullOrWhiteSpace(title)) title = "未命名壁纸";
                var item = new WallpaperItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = title.Trim(),
                    OriginalFileName = Path.GetFileName(sourceFile),
                    StoredFileName = storedFileName,
                    Extension = normalizedExtension,
                    Kind = kind,
                    Width = mediaInfo.Width,
                    Height = mediaInfo.Height,
                    DurationMs = mediaInfo.DurationMs,
                    FrameRate = mediaInfo.FrameRate,
                    FileSize = new FileInfo(copiedFile).Length,
                    Sha256 = sha256,
                    ImportedAt = DateTime.Now,
                    ThumbnailFile = thumbnailFileName,
                    ThumbnailPath = thumbnailPath,
                    Source = string.IsNullOrWhiteSpace(sourceOverride) ? "本地导入" : sourceOverride
                };

                try
                {
                    _repository.InsertWallpaper(item);
                }
                catch
                {
                    TryDeleteFile(copiedFile);
                    TryDeleteFile(thumbnailPath);
                    throw;
                }

                importedHashes.Add(sha256);
                result.Imported.Add(item);
                AppLog.Info("Imported wallpaper '" + item.Title + "' as " + storedFileName);
            }
            catch (Exception ex)
            {
                AppLog.Error("Import failed for '" + sourceFile + "'", ex);
                if (copiedFile != null) TryDeleteFile(copiedFile);
                if (thumbnailPath != null) TryDeleteFile(thumbnailPath);
                result.Failures.Add(new ImportFailure(sourceFile, FriendlyImportError(ex)));
            }
        }

        private static string FriendlyImportError(Exception exception)
        {
            if (exception is InvalidOperationException) return exception.Message;
            if (exception is UnauthorizedAccessException) return "没有权限读取文件或写入素材库。";
            if (exception is IOException) return "文件读取或复制失败：" + exception.Message;
            return "导入失败：" + exception.Message;
        }

        private static void TryDeleteFile(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch { }
        }

        private void ReloadWallpapers()
        {
            _wallpapers = _repository.GetAllWallpapers();
        }

        public void DeleteWallpaper(WallpaperItem item)
        {
            if (item == null) throw new ArgumentNullException("item");
            _repository.DeleteWallpaper(item.Id);
            string managedFile = GetWallpaperFilePath(item);
            TryDeleteFile(managedFile);
            if (!string.IsNullOrEmpty(item.ThumbnailPath)) TryDeleteFile(item.ThumbnailPath);
            ReloadWallpapers();
            RaiseLibraryChanged();
            RaisePlaylistsChanged();
            AppLog.Info("Deleted wallpaper '" + item.Title + "' (" + item.Id + ").");
        }

        public List<Playlist> GetPlaylists()
        {
            return _repository.GetPlaylists();
        }

        public List<WallpaperItem> GetPlaylistItems(string playlistId)
        {
            return _repository.GetPlaylistItems(playlistId);
        }

        public HashSet<string> GetPlaylistIdsForWallpaper(string wallpaperId)
        {
            return _repository.GetPlaylistIdsForWallpaper(wallpaperId);
        }

        public string CreatePlaylist(string name)
        {
            string clean = ValidatePlaylistName(name, null);
            string id = Guid.NewGuid().ToString("N");
            _repository.CreatePlaylist(id, clean, DateTime.Now);
            RaisePlaylistsChanged();
            return id;
        }

        public void RenamePlaylist(string playlistId, string newName)
        {
            string clean = ValidatePlaylistName(newName, playlistId);
            _repository.RenamePlaylist(playlistId, clean, DateTime.Now);
            RaisePlaylistsChanged();
        }

        public void DeletePlaylist(string playlistId)
        {
            _repository.DeletePlaylist(playlistId);
            RaisePlaylistsChanged();
        }

        public void AddToPlaylist(string playlistId, string wallpaperId)
        {
            _repository.AddToPlaylist(playlistId, wallpaperId, DateTime.Now);
            RaisePlaylistsChanged();
        }

        public void RemoveFromPlaylist(string playlistId, string wallpaperId)
        {
            _repository.RemoveFromPlaylist(playlistId, wallpaperId, DateTime.Now);
            RaisePlaylistsChanged();
        }

        public void SetWallpaperPlaylists(string wallpaperId, IEnumerable<string> playlistIds)
        {
            var desired = new HashSet<string>(playlistIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var existing = _repository.GetPlaylistIdsForWallpaper(wallpaperId);
            bool changed = false;
            foreach (string playlistId in existing.Where(id => !desired.Contains(id)).ToList())
            {
                _repository.RemoveFromPlaylist(playlistId, wallpaperId, DateTime.Now);
                changed = true;
            }
            foreach (string playlistId in desired.Where(id => !existing.Contains(id)))
            {
                _repository.AddToPlaylist(playlistId, wallpaperId, DateTime.Now);
                changed = true;
            }
            if (changed) RaisePlaylistsChanged();
        }

        public void SetPlaylistWallpapers(string playlistId, IEnumerable<string> wallpaperIds)
        {
            var desiredOrder = (wallpaperIds ?? Enumerable.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var desired = new HashSet<string>(desiredOrder, StringComparer.OrdinalIgnoreCase);
            var existingItems = _repository.GetPlaylistItems(playlistId);
            var existingIds = new HashSet<string>(existingItems.Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
            bool changed = false;

            foreach (WallpaperItem existing in existingItems.Where(item => !desired.Contains(item.Id)))
            {
                _repository.RemoveFromPlaylist(playlistId, existing.Id, DateTime.Now);
                changed = true;
            }
            foreach (string wallpaperId in desiredOrder.Where(id => !existingIds.Contains(id)))
            {
                _repository.AddToPlaylist(playlistId, wallpaperId, DateTime.Now);
                changed = true;
            }
            if (changed) RaisePlaylistsChanged();
        }

        private string ValidatePlaylistName(string name, string excludingPlaylistId)
        {
            string clean = (name ?? string.Empty).Trim();
            if (clean.Length == 0) throw new ArgumentException("播放列表名称不能为空。");
            if (clean.Length > 40) throw new ArgumentException("播放列表名称不能超过 40 个字符。");
            bool duplicate = GetPlaylists().Any(p =>
                !string.Equals(p.Id, excludingPlaylistId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(p.Name, clean, StringComparison.OrdinalIgnoreCase));
            if (duplicate) throw new InvalidOperationException("已存在同名播放列表。");
            return clean;
        }

        private static bool TryGetKind(string extension, out MediaKind kind)
        {
            if (VideoExtensions.Contains(extension)) { kind = MediaKind.Video; return true; }
            if (ImageExtensions.Contains(extension)) { kind = MediaKind.Image; return true; }
            if (GifExtensions.Contains(extension)) { kind = MediaKind.Gif; return true; }
            kind = MediaKind.Image;
            return false;
        }

        private static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] hash = sha.ComputeHash(stream);
                return string.Concat(hash.Select(b => b.ToString("x2")));
            }
        }

        private void RaiseLibraryChanged()
        {
            EventHandler handler = LibraryChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void RaisePlaylistsChanged()
        {
            EventHandler handler = PlaylistsChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }
}
