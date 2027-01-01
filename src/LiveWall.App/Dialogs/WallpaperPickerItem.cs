using System.ComponentModel;
using LiveWall.Core.Models;

namespace LiveWall.App.Dialogs
{
    public sealed class WallpaperPickerItem : INotifyPropertyChanged
    {
        private bool _isChecked;

        public WallpaperPickerItem(WallpaperItem item, bool isChecked)
        {
            Item = item;
            _isChecked = isChecked;
        }

        public WallpaperItem Item { get; private set; }

        public bool IsChecked
        {
            get { return _isChecked; }
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                PropertyChangedEventHandler handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("IsChecked"));
            }
        }

        public string MetaText
        {
            get { return Item.KindLabel + " · " + Item.ResolutionText + " · " + Item.SizeText; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
