using System;

namespace LiveWall.Core.Playback
{
    public sealed class WindowDescriptor
    {
        public IntPtr Handle { get; set; }
        public int ProcessId { get; set; }
        public string ClassName { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsVisible { get; set; }
        public bool IsMinimized { get; set; }
        public bool IsCloaked { get; set; }
        public bool IsOwnProcess { get; set; }
    }
}
