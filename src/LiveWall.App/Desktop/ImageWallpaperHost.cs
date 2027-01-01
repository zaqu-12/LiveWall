using System.Drawing;
using LiveWall.Core.Models;

namespace LiveWall.App.Desktop
{
    internal sealed class ImageWallpaperHost : WallpaperHostBase
    {
        private ImageWallpaperForm _imageForm;

        public void Attach(
            string filePath,
            MediaKind kind,
            Rectangle bounds,
            WallpaperScaleMode scaleMode,
            double speed)
        {
            var form = new ImageWallpaperForm(filePath, kind, scaleMode, speed);
            _imageForm = form;
            try
            {
                AttachForm(form, bounds, kind == MediaKind.Gif ? "GIF" : "image");
            }
            catch
            {
                _imageForm = null;
                throw;
            }
        }

        public void SetScaleMode(WallpaperScaleMode scaleMode)
        {
            if (_imageForm != null && !_imageForm.IsDisposed) _imageForm.SetScaleMode(scaleMode);
        }

        public void SetSpeed(double speed)
        {
            if (_imageForm != null && !_imageForm.IsDisposed) _imageForm.SetSpeed(speed);
        }

        public void SetPaused(bool paused)
        {
            if (_imageForm != null && !_imageForm.IsDisposed) _imageForm.SetPaused(paused);
        }
    }
}
