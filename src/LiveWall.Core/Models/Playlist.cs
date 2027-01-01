using System;
using System.ComponentModel;
using System.Globalization;

namespace LiveWall.Core.Models
{
    public sealed class Playlist : INotifyPropertyChanged
    {
        private bool _isSelected;

        public string Id { get; set; }
        public string Name { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int ItemCount { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChangedEventHandler handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("IsSelected"));
            }
        }

        public string UpdatedAtText
        {
            get { return UpdatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        }
    }
}
