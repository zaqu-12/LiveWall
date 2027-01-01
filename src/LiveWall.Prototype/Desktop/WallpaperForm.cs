using System;
using System.Drawing;
using System.Windows.Forms;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;

namespace LiveWall.Prototype.Desktop
{
    internal sealed class WallpaperForm : Form
    {
        public VideoView VideoView { get; private set; }

        public WallpaperForm(MediaPlayer player)
        {
            if (player == null)
            {
                throw new ArgumentNullException("player");
            }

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
