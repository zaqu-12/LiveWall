using System.Collections.Generic;
using System.IO;

namespace LiveWall.Core.Models
{
    public sealed class ImportFailure
    {
        public ImportFailure(string filePath, string reason)
        {
            FilePath = filePath;
            Reason = reason;
        }

        public string FilePath { get; private set; }
        public string Reason { get; private set; }
        public string FileName { get { return Path.GetFileName(FilePath); } }
    }

    public sealed class ImportResult
    {
        public ImportResult()
        {
            Imported = new List<WallpaperItem>();
            Duplicates = new List<string>();
            Failures = new List<ImportFailure>();
        }

        public List<WallpaperItem> Imported { get; private set; }
        public List<string> Duplicates { get; private set; }
        public List<ImportFailure> Failures { get; private set; }

        public int ImportedCount { get { return Imported.Count; } }
        public int DuplicateCount { get { return Duplicates.Count; } }
        public int FailureCount { get { return Failures.Count; } }
    }
}
