using System.ComponentModel;
using LiveWall.Core.Models;

namespace LiveWall.App.Views
{
    public sealed class PlaylistRowItem : INotifyPropertyChanged
    {
        private bool _isPlaying;

        public PlaylistRowItem(int index, WallpaperItem item)
        {
            Index = index;
            Item = item;
        }

        public int Index { get; private set; }
        public WallpaperItem Item { get; private set; }

        public bool IsPlaying
        {
            get { return _isPlaying; }
            set
            {
                if (_isPlaying == value) return;
                _isPlaying = value;
                PropertyChangedEventHandler handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("IsPlaying"));
            }
        }

        public string MetaText
        {
            get
            {
                string meta = Item.KindLabel + " · " + Item.ResolutionText;
                if (!string.IsNullOrEmpty(Item.DurationText)) meta += " · " + Item.DurationText;
                return meta;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
