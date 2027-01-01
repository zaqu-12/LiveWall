using System;

namespace LiveWall.App.Desktop
{
    internal interface IWallpaperHost : IDisposable
    {
        bool IsAttachmentValid(out string reason);
        IntPtr HostWindowHandle { get; }
    }
}
