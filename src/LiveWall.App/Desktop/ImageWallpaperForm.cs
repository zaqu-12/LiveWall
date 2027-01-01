using System;
using System.Drawing;
using System.Windows.Forms;
using LiveWall.Core.Models;

namespace LiveWall.App.Desktop
{
    internal sealed class ImageWallpaperForm : Form
    {
        public DesktopMediaCanvas Canvas { get; private set; }

        public ImageWallpaperForm(string filePath, MediaKind kind)
        {
            Text = "LiveWall wallpaper host";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(320, 180);
            BackColor = Color.Black;
            AutoScaleMode = AutoScaleMode.None;
            Canvas = new DesktopMediaCanvas(filePath, kind == MediaKind.Gif) { Dock = DockStyle.Fill };
            Controls.Add(Canvas);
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
