using System;
using System.Drawing;
using System.Windows.Forms;

namespace LiveWall.FullscreenProbe
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var form = new Form
            {
                Text = "LiveWall Fullscreen Probe",
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                Bounds = Screen.PrimaryScreen.Bounds,
                TopMost = true,
                BackColor = Color.FromArgb(20, 42, 76)
            };
            form.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 28f, FontStyle.Bold),
                Text = "全屏应用测试窗口\n用于验证 LiveWall 自动暂停"
            });
            Application.Run(form);
        }
    }
}
