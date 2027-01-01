using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using LiveWall.Core.Models;

namespace LiveWall.Core.Services
{
    public sealed class WallpaperRepository
    {
        private const string WallpaperColumns =
            "Id,Title,OriginalFileName,StoredFileName,Extension,Kind,Width,Height,DurationMs,FrameRate,FileSize,Sha256,ImportedAt,ThumbnailFile,Source";

        private readonly AppPaths _paths;

        public WallpaperRepository(AppPaths paths)
        {
            _paths = paths;
        }

        public void Initialize()
        {
            string directory = Path.GetDirectoryName(_paths.DatabasePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = @"
CREATE TABLE IF NOT EXISTS Wallpapers (
    Id TEXT PRIMARY KEY NOT NULL,
    Title TEXT NOT NULL,
    OriginalFileName TEXT NOT NULL,
    StoredFileName TEXT NOT NULL,
    Extension TEXT NOT NULL,
    Kind INTEGER NOT NULL,
    Width INTEGER NOT NULL,
    Height INTEGER NOT NULL,
    DurationMs INTEGER NOT NULL,
    FrameRate REAL NOT NULL,
    FileSize INTEGER NOT NULL,
    Sha256 TEXT NOT NULL UNIQUE,
    ImportedAt TEXT NOT NULL,
    ThumbnailFile TEXT NULL,
    Source TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Playlists (
    Id TEXT PRIMARY KEY NOT NULL,
    Name TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS PlaylistItems (
    PlaylistId TEXT NOT NULL,
    WallpaperId TEXT NOT NULL,
    Position INTEGER NOT NULL,
    PRIMARY KEY (PlaylistId, WallpaperId),
    FOREIGN KEY (PlaylistId) REFERENCES Playlists(Id) ON DELETE CASCADE,
    FOREIGN KEY (WallpaperId) REFERENCES Wallpapers(Id) ON DELETE CASCADE
);";
                command.ExecuteNonQuery();
            }
        }

        private SQLiteConnection Open()
        {
            var connection = new SQLiteConnection("Data Source=" + _paths.DatabasePath + ";Version=3;Foreign Keys=True;");
            connection.Open();
            using (SQLiteCommand pragma = connection.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys=ON;";
                pragma.ExecuteNonQuery();
            }
            return connection;
        }

        public WallpaperItem GetWallpaperBySha(string sha256)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT " + WallpaperColumns + " FROM Wallpapers WHERE Sha256=@sha LIMIT 1;";
                command.Parameters.AddWithValue("@sha", sha256);
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    return reader.Read() ? ReadWallpaper(reader) : null;
                }
            }
        }

        public List<WallpaperItem> GetAllWallpapers()
        {
            var result = new List<WallpaperItem>();
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT " + WallpaperColumns + " FROM Wallpapers ORDER BY ImportedAt DESC, Id DESC;";
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read()) result.Add(ReadWallpaper(reader));
                }
            }
            return result;
        }

        public void InsertWallpaper(WallpaperItem item)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    "INSERT INTO Wallpapers (" + WallpaperColumns + ") VALUES " +
                    "(@Id,@Title,@OriginalFileName,@StoredFileName,@Extension,@Kind,@Width,@Height,@DurationMs,@FrameRate,@FileSize,@Sha256,@ImportedAt,@ThumbnailFile,@Source);";
                AddWallpaperParameters(command, item);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteWallpaper(string id)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM Wallpapers WHERE Id=@id;";
                command.Parameters.AddWithValue("@id", id);
                command.ExecuteNonQuery();
            }
        }

        public List<Playlist> GetPlaylists()
        {
            var result = new List<Playlist>();
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT p.Id, p.Name, p.CreatedAt, p.UpdatedAt,
       (SELECT COUNT(*) FROM PlaylistItems pi WHERE pi.PlaylistId = p.Id)
FROM Playlists p
ORDER BY p.UpdatedAt DESC, p.CreatedAt DESC;";
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(new Playlist
                        {
                            Id = reader.GetString(0),
                            Name = reader.GetString(1),
                            CreatedAt = ParseDate(reader.GetString(2)),
                            UpdatedAt = ParseDate(reader.GetString(3)),
                            ItemCount = reader.GetInt32(4)
                        });
                    }
                }
            }
            return result;
        }

        public void CreatePlaylist(string id, string name, DateTime now)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Playlists (Id,Name,CreatedAt,UpdatedAt) VALUES (@id,@name,@now,@now);";
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@name", name);
                command.Parameters.AddWithValue("@now", FormatDate(now));
                command.ExecuteNonQuery();
            }
        }

        public void RenamePlaylist(string id, string name, DateTime now)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE Playlists SET Name=@name, UpdatedAt=@now WHERE Id=@id;";
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@name", name);
                command.Parameters.AddWithValue("@now", FormatDate(now));
                command.ExecuteNonQuery();
            }
        }

        public void DeletePlaylist(string id)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM Playlists WHERE Id=@id;";
                command.Parameters.AddWithValue("@id", id);
                command.ExecuteNonQuery();
            }
        }

        public List<WallpaperItem> GetPlaylistItems(string playlistId)
        {
            var result = new List<WallpaperItem>();
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    "SELECT w.Id,w.Title,w.OriginalFileName,w.StoredFileName,w.Extension,w.Kind,w.Width,w.Height,w.DurationMs,w.FrameRate,w.FileSize,w.Sha256,w.ImportedAt,w.ThumbnailFile,w.Source " +
                    "FROM PlaylistItems pi JOIN Wallpapers w ON w.Id=pi.WallpaperId " +
                    "WHERE pi.PlaylistId=@id ORDER BY pi.Position ASC, w.ImportedAt DESC;";
                command.Parameters.AddWithValue("@id", playlistId);
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read()) result.Add(ReadWallpaper(reader));
                }
            }
            return result;
        }

        public HashSet<string> GetPlaylistIdsForWallpaper(string wallpaperId)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (SQLiteConnection connection = Open())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT PlaylistId FROM PlaylistItems WHERE WallpaperId=@id;";
                command.Parameters.AddWithValue("@id", wallpaperId);
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read()) result.Add(reader.GetString(0));
                }
            }
            return result;
        }

        public void AddToPlaylist(string playlistId, string wallpaperId, DateTime now)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteTransaction transaction = connection.BeginTransaction())
            {
                int nextPosition;
                using (SQLiteCommand positionCommand = connection.CreateCommand())
                {
                    positionCommand.Transaction = transaction;
                    positionCommand.CommandText = "SELECT IFNULL(MAX(Position), -1) + 1 FROM PlaylistItems WHERE PlaylistId=@playlist;";
                    positionCommand.Parameters.AddWithValue("@playlist", playlistId);
                    nextPosition = Convert.ToInt32(positionCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
                }
                using (SQLiteCommand insertCommand = connection.CreateCommand())
                {
                    insertCommand.Transaction = transaction;
                    insertCommand.CommandText = "INSERT OR IGNORE INTO PlaylistItems (PlaylistId,WallpaperId,Position) VALUES (@playlist,@wallpaper,@position);";
                    insertCommand.Parameters.AddWithValue("@playlist", playlistId);
                    insertCommand.Parameters.AddWithValue("@wallpaper", wallpaperId);
                    insertCommand.Parameters.AddWithValue("@position", nextPosition);
                    insertCommand.ExecuteNonQuery();
                }
                using (SQLiteCommand updateCommand = connection.CreateCommand())
                {
                    updateCommand.Transaction = transaction;
                    updateCommand.CommandText = "UPDATE Playlists SET UpdatedAt=@now WHERE Id=@playlist;";
                    updateCommand.Parameters.AddWithValue("@now", FormatDate(now));
                    updateCommand.Parameters.AddWithValue("@playlist", playlistId);
                    updateCommand.ExecuteNonQuery();
                }
                transaction.Commit();
            }
        }

        public void RemoveFromPlaylist(string playlistId, string wallpaperId, DateTime now)
        {
            using (SQLiteConnection connection = Open())
            using (SQLiteTransaction transaction = connection.BeginTransaction())
            {
                int removedPosition = -1;
                using (SQLiteCommand findCommand = connection.CreateCommand())
                {
                    findCommand.Transaction = transaction;
                    findCommand.CommandText = "SELECT Position FROM PlaylistItems WHERE PlaylistId=@playlist AND WallpaperId=@wallpaper;";
                    findCommand.Parameters.AddWithValue("@playlist", playlistId);
                    findCommand.Parameters.AddWithValue("@wallpaper", wallpaperId);
                    object value = findCommand.ExecuteScalar();
                    if (value == null || value == DBNull.Value) return;
                    removedPosition = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                }
                using (SQLiteCommand deleteCommand = connection.CreateCommand())
                {
                    deleteCommand.Transaction = transaction;
                    deleteCommand.CommandText = "DELETE FROM PlaylistItems WHERE PlaylistId=@playlist AND WallpaperId=@wallpaper;";
                    deleteCommand.Parameters.AddWithValue("@playlist", playlistId);
                    deleteCommand.Parameters.AddWithValue("@wallpaper", wallpaperId);
                    deleteCommand.ExecuteNonQuery();
                }
                using (SQLiteCommand reorderCommand = connection.CreateCommand())
                {
                    reorderCommand.Transaction = transaction;
                    reorderCommand.CommandText = "UPDATE PlaylistItems SET Position=Position-1 WHERE PlaylistId=@playlist AND Position>@position;";
                    reorderCommand.Parameters.AddWithValue("@playlist", playlistId);
                    reorderCommand.Parameters.AddWithValue("@position", removedPosition);
                    reorderCommand.ExecuteNonQuery();
                }
                using (SQLiteCommand updateCommand = connection.CreateCommand())
                {
                    updateCommand.Transaction = transaction;
                    updateCommand.CommandText = "UPDATE Playlists SET UpdatedAt=@now WHERE Id=@playlist;";
                    updateCommand.Parameters.AddWithValue("@now", FormatDate(now));
                    updateCommand.Parameters.AddWithValue("@playlist", playlistId);
                    updateCommand.ExecuteNonQuery();
                }
                transaction.Commit();
            }
        }

        private void AddWallpaperParameters(SQLiteCommand command, WallpaperItem item)
        {
            command.Parameters.AddWithValue("@Id", item.Id);
            command.Parameters.AddWithValue("@Title", item.Title);
            command.Parameters.AddWithValue("@OriginalFileName", item.OriginalFileName);
            command.Parameters.AddWithValue("@StoredFileName", item.StoredFileName);
            command.Parameters.AddWithValue("@Extension", item.Extension);
            command.Parameters.AddWithValue("@Kind", (int)item.Kind);
            command.Parameters.AddWithValue("@Width", item.Width);
            command.Parameters.AddWithValue("@Height", item.Height);
            command.Parameters.AddWithValue("@DurationMs", item.DurationMs);
            command.Parameters.AddWithValue("@FrameRate", item.FrameRate);
            command.Parameters.AddWithValue("@FileSize", item.FileSize);
            command.Parameters.AddWithValue("@Sha256", item.Sha256);
            command.Parameters.AddWithValue("@ImportedAt", FormatDate(item.ImportedAt));
            command.Parameters.AddWithValue("@ThumbnailFile", (object)item.ThumbnailFile ?? DBNull.Value);
            command.Parameters.AddWithValue("@Source", item.Source ?? "本地导入");
        }

        private WallpaperItem ReadWallpaper(SQLiteDataReader reader)
        {
            string thumbnailFile = reader.IsDBNull(13) ? null : reader.GetString(13);
            return new WallpaperItem
            {
                Id = reader.GetString(0),
                Title = reader.GetString(1),
                OriginalFileName = reader.GetString(2),
                StoredFileName = reader.GetString(3),
                Extension = reader.GetString(4),
                Kind = (MediaKind)reader.GetInt32(5),
                Width = reader.GetInt32(6),
                Height = reader.GetInt32(7),
                DurationMs = reader.GetInt64(8),
                FrameRate = reader.GetDouble(9),
                FileSize = reader.GetInt64(10),
                Sha256 = reader.GetString(11),
                ImportedAt = ParseDate(reader.GetString(12)),
                ThumbnailFile = thumbnailFile,
                ThumbnailPath = string.IsNullOrEmpty(thumbnailFile) ? null : Path.Combine(_paths.ThumbnailsDirectory, thumbnailFile),
                Source = reader.GetString(14)
            };
        }

        private static string FormatDate(DateTime value)
        {
            return value.ToString("o", CultureInfo.InvariantCulture);
        }

        private static DateTime ParseDate(string value)
        {
            DateTime parsed;
            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed)) return parsed;
            return DateTime.MinValue;
        }
    }
}
