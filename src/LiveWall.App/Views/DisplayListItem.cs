using System.ComponentModel;
using LiveWall.Core.Models;

namespace LiveWall.App.Views
{
    public sealed class DisplayListItem : INotifyPropertyChanged
    {
        private string _statusText;

        public DisplayListItem(DisplayDescriptor display, string statusText)
        {
            Display = display;
            _statusText = statusText;
        }

        public DisplayDescriptor Display { get; private set; }
        public string Label { get { return Display.Label; } }

        public string StatusText
        {
            get { return _statusText; }
            set
            {
                if (_statusText == value) return;
                _statusText = value;
                PropertyChangedEventHandler handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("StatusText"));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
