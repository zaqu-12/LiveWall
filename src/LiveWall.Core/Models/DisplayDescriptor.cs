using System;

namespace LiveWall.Core.Models
{
    /// <summary>
    /// Geometry and identity of one physical display. The stable monitor id is the
    /// Windows device name (for example \\.\DISPLAY1), which is also the key used
    /// for per-display settings.
    /// </summary>
    public sealed class DisplayDescriptor
    {
        public string Id { get; set; }
        public string DeviceName { get; set; }
        public string Label { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsPrimary { get; set; }
        public bool IsConnected { get; set; }

        public bool Contains(int pointX, int pointY)
        {
            return pointX >= X && pointX < X + Width && pointY >= Y && pointY < Y + Height;
        }

        public bool IsValid
        {
            get { return !string.IsNullOrWhiteSpace(Id) && Width > 0 && Height > 0; }
        }
    }
}
