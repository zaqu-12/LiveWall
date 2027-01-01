using System;
using System.ComponentModel;
using System.Globalization;

namespace LiveWall.Core.Models
{
    public sealed class WallpaperItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        private bool _isPlaying;

        public string Id { get; set; }
        public string Title { get; set; }
        public string OriginalFileName { get; set; }
        public string StoredFileName { get; set; }
        public string Extension { get; set; }
        public MediaKind Kind { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public long DurationMs { get; set; }
        public double FrameRate { get; set; }
        public long FileSize { get; set; }
        public string Sha256 { get; set; }
        public DateTime ImportedAt { get; set; }
        public string ThumbnailFile { get; set; }
        public string ThumbnailPath { get; set; }
        public string Source { get; set; }

        public bool IsOfficial
        {
            get { return !string.IsNullOrEmpty(Source) && Source.StartsWith("官方精选", StringComparison.Ordinal); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged("IsSelected");
            }
        }

        public bool IsPlaying
        {
            get { return _isPlaying; }
            set
            {
                if (_isPlaying == value) return;
                _isPlaying = value;
                OnPropertyChanged("IsPlaying");
            }
        }

        public string KindLabel
        {
            get
            {
                switch (Kind)
                {
                    case MediaKind.Video: return "视频";
                    case MediaKind.Gif: return "GIF";
                    default: return "图片";
                }
            }
        }

        public string BadgeText
        {
            get
            {
                if (Kind == MediaKind.Image) return "图片";
                string prefix = Kind == MediaKind.Video ? "视频" : "GIF";
                return string.IsNullOrEmpty(DurationText) ? prefix : prefix + " · " + DurationText;
            }
        }

        public string DurationText
        {
            get { return DurationMs > 0 ? FormatDuration(DurationMs) : string.Empty; }
        }

        public string ResolutionText
        {
            get { return Width > 0 && Height > 0 ? Width.ToString(CultureInfo.InvariantCulture) + " × " + Height.ToString(CultureInfo.InvariantCulture) : "—"; }
        }

        public string FrameRateText
        {
            get
            {
                if (Kind != MediaKind.Video || FrameRate <= 0) return string.Empty;
                // Older Stage 2 libraries were built before Shell frame rates were normalised
                // from thousandths of fps; handle those stored values defensively.
                double fps = FrameRate >= 1000 ? FrameRate / 1000.0 : FrameRate;
                return fps.ToString("0.##", CultureInfo.InvariantCulture) + " fps";
            }
        }

        public string FormatText
        {
            get { return (Extension ?? string.Empty).TrimStart('.').ToUpperInvariant(); }
        }

        public string SizeText
        {
            get
            {
                if (FileSize >= 1073741824L) return (FileSize / 1073741824.0).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
                if (FileSize >= 1048576L) return (FileSize / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
                return (FileSize / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
            }
        }

        public string ImportedAtText
        {
            get { return ImportedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); }
        }

        public static string FormatDuration(long milliseconds)
        {
            var span = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
            return span.TotalHours >= 1
                ? span.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
                : span.ToString(@"mm\:ss", CultureInfo.InvariantCulture);
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
