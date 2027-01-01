using System.Drawing;
using LiveWall.Core.Models;

namespace LiveWall.App.Desktop
{
    internal sealed class ImageWallpaperHost : WallpaperHostBase
    {
        public void Attach(string filePath, MediaKind kind, Rectangle bounds)
        {
            AttachForm(new ImageWallpaperForm(filePath, kind), bounds, kind == MediaKind.Gif ? "GIF" : "image");
        }
    }
}
