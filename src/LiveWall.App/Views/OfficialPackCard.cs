using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using LiveWall.Core.Official;

namespace LiveWall.App.Views
{
    public sealed class OfficialPackCard : INotifyPropertyChanged
    {
        private bool _isBusy;
        private bool _interactionEnabled = true;
        private string _coverImagePath;
        private string _statusBadge;
        private string _actionText;
        private string _cacheText;
        private double _progressPercent;
        private string _progressText;

        public OfficialPackCard(OfficialPack pack)
        {
            Pack = pack;
            Name = pack.Name;
            Description = pack.Description;
            MetaLine = "版本 " + pack.Version + " · " + pack.Items.Count + " 张 · " + FormatBytes(pack.PackageSize);
            ItemsLine = "含：" + string.Join(" · ", pack.Items.Select(item => item.Title));
            LicenseLine = "许可 " + pack.License + " · 来源 " + pack.Source;
            _statusBadge = "未安装";
            _actionText = "下载并导入";
            _cacheText = "下载大小 " + FormatBytes(pack.PackageSize);
            _progressText = string.Empty;
        }

        public OfficialPack Pack { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public string MetaLine { get; private set; }
        public string ItemsLine { get; private set; }
        public string LicenseLine { get; private set; }

        public string CoverImagePath
        {
            get { return _coverImagePath; }
            set
            {
                if (_coverImagePath == value) return;
                _coverImagePath = value;
                OnPropertyChanged("CoverImagePath");
            }
        }

        public string StatusBadge
        {
            get { return _statusBadge; }
            set
            {
                if (_statusBadge == value) return;
                _statusBadge = value;
                OnPropertyChanged("StatusBadge");
            }
        }

        public string ActionText
        {
            get { return _actionText; }
            set
            {
                if (_actionText == value) return;
                _actionText = value;
                OnPropertyChanged("ActionText");
            }
        }

        public string CacheText
        {
            get { return _cacheText; }
            set
            {
                if (_cacheText == value) return;
                _cacheText = value;
                OnPropertyChanged("CacheText");
            }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged("IsBusy");
                OnPropertyChanged("CanActivate");
            }
        }

        public bool CanActivate
        {
            get { return _interactionEnabled && !_isBusy; }
        }

        public double ProgressPercent
        {
            get { return _progressPercent; }
            set
            {
                if (Math.Abs(_progressPercent - value) < 0.001) return;
                _progressPercent = value;
                OnPropertyChanged("ProgressPercent");
            }
        }

        public string ProgressText
        {
            get { return _progressText; }
            set
            {
                if (_progressText == value) return;
                _progressText = value;
                OnPropertyChanged("ProgressText");
            }
        }

        public void SetInteractionEnabled(bool enabled)
        {
            if (_interactionEnabled == enabled) return;
            _interactionEnabled = enabled;
            OnPropertyChanged("CanActivate");
        }

        public void SetState(string statusBadge, string actionText, string cacheText)
        {
            StatusBadge = statusBadge;
            ActionText = actionText;
            CacheText = cacheText;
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
