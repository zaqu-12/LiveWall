using System.Drawing;
using LibVLCSharp.Shared;

namespace LiveWall.App.Desktop
{
    internal sealed class VideoWallpaperHost : WallpaperHostBase
    {
        public void Attach(MediaPlayer player, Rectangle bounds)
        {
            if (player == null) throw new System.ArgumentNullException("player");
            AttachForm(new VideoWallpaperForm(player), bounds, "video");
        }
    }
}
