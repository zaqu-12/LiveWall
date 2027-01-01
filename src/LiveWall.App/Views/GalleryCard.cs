using System;
using System.ComponentModel;
using System.Globalization;
using LiveWall.Core.Gallery;

namespace LiveWall.App.Views
{
    public sealed class GalleryCard : INotifyPropertyChanged
    {
        private bool _isBusy;
        private bool _inLibrary;
        private string _actionText = "下载并设为桌面";
        private string _secondaryText = "仅下载到壁纸库";
        private double _progressPercent;
        private string _progressText = string.Empty;
        private string _statusText = string.Empty;

        public GalleryCard(OnlineGalleryItem item)
        {
            Item = item;
            Title = item.Title;
            Description = item.Description;
            MetaLine = item.Width + "×" + item.Height + " · " + FormatBytes(item.ImageSize) + " · " + item.License;
            SourceLine = item.Source + " · " + item.Author;
            ThumbUrl = item.ThumbUri == null ? string.Empty : item.ThumbUri.AbsoluteUri;
            PrimaryAutomationId = "GallerySet_" + item.Id;
            SecondaryAutomationId = "GalleryDownload_" + item.Id;
        }

        public OnlineGalleryItem Item { get; private set; }
        public string Title { get; private set; }
        public string Description { get; private set; }
        public string MetaLine { get; private set; }
        public string SourceLine { get; private set; }
        public string ThumbUrl { get; private set; }
        public string PrimaryAutomationId { get; private set; }
        public string SecondaryAutomationId { get; private set; }

        public string ActionText
        {
            get { return _actionText; }
            private set
            {
                if (_actionText == value) return;
                _actionText = value;
                OnPropertyChanged("ActionText");
            }
        }

        public string SecondaryText
        {
            get { return _secondaryText; }
            private set
            {
                if (_secondaryText == value) return;
                _secondaryText = value;
                OnPropertyChanged("SecondaryText");
            }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            private set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged("IsBusy");
                OnPropertyChanged("CanActivate");
                OnPropertyChanged("CanSecondary");
            }
        }

        public bool IsInLibrary { get { return _inLibrary; } }
        public bool CanActivate { get { return !_isBusy; } }
        public bool CanSecondary { get { return !_isBusy && !_inLibrary; } }

        public double ProgressPercent
        {
            get { return _progressPercent; }
            private set
            {
                if (Math.Abs(_progressPercent - value) < 0.001) return;
                _progressPercent = value;
                OnPropertyChanged("ProgressPercent");
            }
        }

        public string ProgressText
        {
            get { return _progressText; }
            private set
            {
                if (_progressText == value) return;
                _progressText = value;
                OnPropertyChanged("ProgressText");
            }
        }

        public string StatusText
        {
            get { return _statusText; }
            private set
            {
                if (_statusText == value) return;
                _statusText = value;
                OnPropertyChanged("StatusText");
            }
        }

        public void SetBusy(bool busy)
        {
            if (_isBusy == busy) return;
            _isBusy = busy;
            UpdateActionTexts();
            OnPropertyChanged("IsBusy");
            OnPropertyChanged("CanActivate");
            OnPropertyChanged("CanSecondary");
        }

        public void SetInLibrary(bool inLibrary)
        {
            if (_inLibrary == inLibrary) return;
            _inLibrary = inLibrary;
            UpdateActionTexts();
            OnPropertyChanged("IsInLibrary");
            OnPropertyChanged("CanSecondary");
        }

        public void SetProgress(double percent, string text)
        {
            ProgressPercent = Math.Max(0, Math.Min(100, percent));
            ProgressText = text ?? string.Empty;
        }

        public void SetStatus(string status)
        {
            StatusText = status ?? string.Empty;
        }

        private void UpdateActionTexts()
        {
            if (_isBusy)
            {
                ActionText = "正在下载…";
                SecondaryText = "请稍候";
            }
            else if (_inLibrary)
            {
                ActionText = "设为桌面";
                SecondaryText = "已在壁纸库";
            }
            else
            {
                ActionText = "下载并设为桌面";
                SecondaryText = "仅下载到壁纸库";
            }
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            return Math.Max(1, (long)Math.Round(bytes / 1024.0)).ToString(CultureInfo.InvariantCulture) + " KB";
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
