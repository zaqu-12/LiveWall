using System.Drawing;
using LibVLCSharp.Shared;
using LiveWall.Core.Models;

namespace LiveWall.App.Desktop
{
    internal sealed class VideoWallpaperHost : WallpaperHostBase
    {
        private VideoWallpaperForm _videoForm;

        public void Attach(
            MediaPlayer player,
            Rectangle bounds,
            WallpaperScaleMode scaleMode,
            int sourceWidth,
            int sourceHeight)
        {
            if (player == null) throw new System.ArgumentNullException("player");
            var form = new VideoWallpaperForm(player);
            _videoForm = form;
            form.SetLayout(scaleMode, sourceWidth, sourceHeight);
            AttachForm(form, bounds, "video");
        }

        public void ApplyLayout(WallpaperScaleMode scaleMode, int sourceWidth, int sourceHeight)
        {
            if (_videoForm != null && !_videoForm.IsDisposed) _videoForm.SetLayout(scaleMode, sourceWidth, sourceHeight);
        }
    }
}
