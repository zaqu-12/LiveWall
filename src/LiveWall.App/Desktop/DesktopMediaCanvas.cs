using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using LiveWall.Core.Models;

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
        private WallpaperScaleMode _scaleMode;
        private double _speed;
        private bool _isPaused;
        private bool _disposed;

        public DesktopMediaCanvas(string filePath, bool animateGif, WallpaperScaleMode scaleMode, double speed)
        {
            _scaleMode = scaleMode;
            _speed = Math.Max(0.25, Math.Min(3.0, speed));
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
                            _timer = new Timer { Interval = CurrentDelayForFrame(0) };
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

        public void SetScaleMode(WallpaperScaleMode scaleMode)
        {
            if (_scaleMode == scaleMode) return;
            _scaleMode = scaleMode;
            Invalidate();
        }

        public void SetSpeed(double speed)
        {
            double clean = Math.Max(0.25, Math.Min(3.0, speed));
            if (Math.Abs(_speed - clean) < 0.0001) return;
            _speed = clean;
            if (_timer == null || _frameCount <= 1) return;
            try
            {
                _timer.Interval = CurrentDelayForFrame(_frameIndex);
                if (!_isPaused && !_disposed && IsHandleCreated)
                {
                    _timer.Stop();
                    _timer.Start();
                }
            }
            catch
            {
                // A timer close to disposal may reject an interval update.
            }
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (_timer == null || _frameCount <= 1 || _disposed) return;
            try
            {
                if (paused) _timer.Stop();
                else if (IsHandleCreated) _timer.Start();
            }
            catch
            {
                // A host whose handle was destroyed with Explorer is retired by the engine.
            }
        }

        private int CurrentDelayForFrame(int frameIndex)
        {
            if (_frameDelays == null || _frameDelays.Length == 0) return 100;
            int safeIndex = Math.Max(0, Math.Min(_frameDelays.Length - 1, frameIndex));
            return Math.Max(10, (int)Math.Round(_frameDelays[safeIndex] / Math.Max(0.25, _speed)));
        }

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
            if (_timer != null && _frameCount > 1 && !_isPaused) _timer.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_timer != null) _timer.Stop();
            base.OnHandleDestroyed(e);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_disposed || IsDisposed || _isPaused || _image == null || _frameCount <= 1) return;
            try
            {
                _frameIndex = (_frameIndex + 1) % _frameCount;
                _image.SelectActiveFrame(FrameDimension.Time, _frameIndex);
                _timer.Interval = CurrentDelayForFrame(_frameIndex);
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
                if (_frameCount > 1)
                {
                    // Animated GIFs repaint many times per second on the UI thread. Scaling
                    // with the nearest-neighbour filter is dramatically cheaper than GDI+
                    // bicubic/bilinear filtering and keeps the UI responsive at 1x..3x.
                    graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                    graphics.SmoothingMode = SmoothingMode.None;
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.CompositingQuality = CompositingQuality.HighSpeed;
                }
                else
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = SmoothingMode.HighQuality;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    graphics.CompositingQuality = CompositingQuality.HighQuality;
                }

                if (_scaleMode == WallpaperScaleMode.Stretch)
                {
                    graphics.DrawImage(_image, new Rectangle(0, 0, width, height));
                    return;
                }

                double scale = _scaleMode == WallpaperScaleMode.Fit
                    ? Math.Min((double)width / _image.Width, (double)height / _image.Height)
                    : Math.Max((double)width / _image.Width, (double)height / _image.Height);
                int drawWidth = (int)Math.Ceiling(_image.Width * scale);
                int drawHeight = (int)Math.Ceiling(_image.Height * scale);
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
