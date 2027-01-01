using System;
using System.Drawing;
using System.Windows.Forms;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using LiveWall.Core.Models;

namespace LiveWall.App.Desktop
{
    internal sealed class VideoWallpaperForm : Form
    {
        public VideoView VideoView { get; private set; }
        private readonly MediaPlayer _player;
        private WallpaperScaleMode _scaleMode = WallpaperScaleMode.Fit;
        private int _sourceWidth;
        private int _sourceHeight;

        public VideoWallpaperForm(MediaPlayer player)
        {
            if (player == null) throw new ArgumentNullException("player");
            _player = player;
            Text = "LiveWall wallpaper host";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(320, 180);
            BackColor = Color.Black;
            AutoScaleMode = AutoScaleMode.None;
            VideoView = new VideoView
            {
                Dock = DockStyle.Fill,
                MediaPlayer = player
            };
            Controls.Add(VideoView);
        }

        public void SetLayout(WallpaperScaleMode scaleMode, int sourceWidth, int sourceHeight)
        {
            _scaleMode = scaleMode;
            _sourceWidth = sourceWidth;
            _sourceHeight = sourceHeight;
            LayoutVideo();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutVideo();
        }

        private void LayoutVideo()
        {
            if (VideoView == null || _player == null) return;
            int clientWidth = ClientSize.Width;
            int clientHeight = ClientSize.Height;
            if (clientWidth <= 0 || clientHeight <= 0) return;

            try
            {
                if (_scaleMode == WallpaperScaleMode.Fill && _sourceWidth > 0 && _sourceHeight > 0)
                {
                    _player.AspectRatio = null;
                    VideoView.Dock = DockStyle.None;
                    double scale = Math.Max((double)clientWidth / _sourceWidth, (double)clientHeight / _sourceHeight);
                    int width = Math.Max(clientWidth, (int)Math.Ceiling(_sourceWidth * scale));
                    int height = Math.Max(clientHeight, (int)Math.Ceiling(_sourceHeight * scale));
                    VideoView.Bounds = new Rectangle(
                        (clientWidth - width) / 2,
                        (clientHeight - height) / 2,
                        width,
                        height);
                }
                else
                {
                    VideoView.Dock = DockStyle.Fill;
                    _player.AspectRatio = _scaleMode == WallpaperScaleMode.Stretch
                        ? clientWidth + ":" + clientHeight
                        : null;
                }
            }
            catch
            {
                // The host may be between teardown and reassignment during Explorer recovery.
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams createParams = base.CreateParams;
                createParams.ExStyle |= (int)NativeMethods.WS_EX_NOACTIVATE;
                createParams.ExStyle |= (int)NativeMethods.WS_EX_TOOLWINDOW;
                return createParams;
            }
        }
    }
}
