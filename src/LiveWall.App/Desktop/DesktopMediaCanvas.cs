using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace LiveWall.App.Desktop
{
    /// <summary>
    /// Paints a static image or animates a GIF directly on a desktop host window.
    /// GIF frames are decoded from a memory stream and selected one at a time so a
    /// large animation does not need a full bank of decoded bitmaps.
    /// </summary>
    internal sealed class DesktopMediaCanvas : Control
    {
        private readonly MemoryStream _stream;
        private readonly Image _image;
        private readonly Timer _timer;
        private readonly int _frameCount;
        private readonly int[] _frameDelays;
        private int _frameIndex;
        private bool _disposed;

        public DesktopMediaCanvas(string filePath, bool animateGif)
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.Opaque
                | ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            BackColor = Color.Black;

            byte[] data = File.ReadAllBytes(filePath);
            _stream = new MemoryStream(data, false);
            try
            {
                _image = Image.FromStream(_stream, true, true);
                _frameCount = 1;
                _frameDelays = null;
                if (animateGif)
                {
                    try
                    {
                        _frameCount = _image.GetFrameCount(FrameDimension.Time);
                        if (_frameCount > 1)
                        {
                            _frameDelays = ReadFrameDelays(_image, _frameCount);
                            _timer = new Timer { Interval = _frameDelays[0] };
                            _timer.Tick += Timer_Tick;
                        }
                    }
                    catch
                    {
                        _frameCount = 1;
                    }
                }
            }
            catch
            {
                _stream.Dispose();
                throw;
            }
        }

        public int FrameCount { get { return _frameCount; } }

        private static int[] ReadFrameDelays(Image image, int frameCount)
        {
            int[] delays = new int[frameCount];
            for (int i = 0; i < frameCount; i++) delays[i] = 100;
            try
            {
                PropertyItem property = image.GetPropertyItem(0x5100);
                if (property != null && property.Value != null)
                {
                    int available = Math.Min(frameCount, property.Value.Length / 4);
                    for (int i = 0; i < available; i++)
                    {
                        int hundredths = BitConverter.ToInt32(property.Value, i * 4);
                        int milliseconds = (hundredths > 0 ? hundredths : 10) * 10;
                        delays[i] = Math.Max(20, Math.Min(60000, milliseconds));
                    }
                }
            }
            catch
            {
                // GIFs without frame metadata use the standard 100 ms frame delay.
            }
            return delays;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_timer != null && _frameCount > 1) _timer.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_timer != null) _timer.Stop();
            base.OnHandleDestroyed(e);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_disposed || IsDisposed || _image == null || _frameCount <= 1) return;
            try
            {
                _frameIndex = (_frameIndex + 1) % _frameCount;
                _image.SelectActiveFrame(FrameDimension.Time, _frameIndex);
                _timer.Interval = _frameDelays[_frameIndex];
                Invalidate();
            }
            catch
            {
                _timer.Stop();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // The entire client area is painted in OnPaint with double buffering.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(Color.Black);
            if (_image == null) return;
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            if (width <= 0 || height <= 0) return;

            try
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.CompositingQuality = CompositingQuality.HighQuality;

                // Default Stage 2 behavior is centered cover. Crop/scale choices arrive in Stage 3.
                double scale = Math.Max((double)width / _image.Width, (double)height / _image.Height);
                int drawWidth = (int)Math.Ceiling(_image.Width * scale) + 1;
                int drawHeight = (int)Math.Ceiling(_image.Height * scale) + 1;
                int x = (width - drawWidth) / 2;
                int y = (height - drawHeight) / 2;
                graphics.DrawImage(
                    _image,
                    new Rectangle(x, y, drawWidth, drawHeight),
                    0,
                    0,
                    _image.Width,
                    _image.Height,
                    GraphicsUnit.Pixel);
            }
            catch
            {
                // A desktop host may be torn down while a paint is in flight during Explorer restart.
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Tick -= Timer_Tick;
                    _timer.Dispose();
                }
                if (_image != null) _image.Dispose();
                if (_stream != null) _stream.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
