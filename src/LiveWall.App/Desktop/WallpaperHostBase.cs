using System;
using System.Drawing;
using System.Windows.Forms;
using LiveWall.Core;

namespace LiveWall.App.Desktop
{
    internal abstract class WallpaperHostBase : IWallpaperHost
    {
        private Form _form;
        private IntPtr _hostWindow;
        private IntPtr _workerWindow;
        private Rectangle _bounds;
        private bool _disposed;

        protected void AttachForm(Form form, Rectangle bounds, string contentKind)
        {
            if (form == null) throw new ArgumentNullException("form");
            if (_disposed) throw new ObjectDisposedException(GetType().Name);
            if (_form != null) throw new InvalidOperationException("Wallpaper host is already attached.");

            string diagnostics;
            IntPtr workerWindow = DesktopAttachment.FindOrCreateDesktopHost(out diagnostics);
            try
            {
                form.Show();
                IntPtr hostWindow = form.Handle;
                DesktopAttachment.AttachBehindDesktopIcons(hostWindow, workerWindow, bounds);
                _form = form;
                _hostWindow = hostWindow;
                _workerWindow = workerWindow;
                _bounds = bounds;
                AppLog.Info(string.Format(
                    "Desktop {0} attached: {1}; hostHwnd=0x{2:X}; bounds=({3},{4}) {5}x{6}",
                    contentKind,
                    diagnostics,
                    hostWindow.ToInt64(),
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height));
            }
            catch
            {
                try { form.Close(); } catch { }
                try { form.Dispose(); } catch { }
                throw;
            }
        }

        public bool IsAttachmentValid(out string reason)
        {
            if (_form == null)
            {
                reason = "host-not-created";
                return false;
            }
            if (_form.IsDisposed)
            {
                reason = "host-form-disposed";
                return false;
            }
            if (_hostWindow == IntPtr.Zero || !NativeMethods.IsWindow(_hostWindow))
            {
                reason = string.Format("host-window-invalid(host=0x{0:X})", _hostWindow.ToInt64());
                return false;
            }
            if (_workerWindow == IntPtr.Zero || !NativeMethods.IsWindow(_workerWindow))
            {
                reason = string.Format("worker-window-invalid(worker=0x{0:X})", _workerWindow.ToInt64());
                return false;
            }
            IntPtr parent = NativeMethods.GetParent(_hostWindow);
            if (parent != _workerWindow)
            {
                reason = string.Format("parent-changed(expected=0x{0:X}, actual=0x{1:X})", _workerWindow.ToInt64(), parent.ToInt64());
                return false;
            }
            reason = "ok";
            return true;
        }

        public IntPtr HostWindowHandle { get { return _hostWindow; } }
        public Rectangle Bounds { get { return _bounds; } }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Form form = _form;
            _form = null;
            _hostWindow = IntPtr.Zero;
            _workerWindow = IntPtr.Zero;
            if (form != null)
            {
                try
                {
                    if (!form.IsDisposed) form.Close();
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Closing wallpaper host form failed: " + ex.Message);
                }
                try
                {
                    form.Dispose();
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Disposing wallpaper host form failed: " + ex.Message);
                }
            }
        }
    }
}
