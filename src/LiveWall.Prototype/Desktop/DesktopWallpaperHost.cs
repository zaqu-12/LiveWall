using System;
using System.Drawing;
using LibVLCSharp.Shared;
using LiveWall.Prototype.Diagnostics;

namespace LiveWall.Prototype.Desktop
{
    internal sealed class DesktopWallpaperHost : IDisposable
    {
        private WallpaperForm _form;
        private IntPtr _hostWindow;
        private IntPtr _workerWindow;
        private Rectangle _bounds;
        private bool _disposed;

        public void Attach(MediaPlayer player, Rectangle bounds)
        {
            if (player == null)
            {
                throw new ArgumentNullException("player");
            }

            if (_disposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            if (_form != null)
            {
                throw new InvalidOperationException("Wallpaper host is already attached.");
            }

            string diagnostics;
            IntPtr workerWindow = DesktopAttachment.FindOrCreateDesktopHost(out diagnostics);
            var form = new WallpaperForm(player);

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
                    "Desktop attached: {0}; hostHwnd=0x{1:X}; parentAfter=0x{2:X}; bounds=({3},{4}) {5}x{6}; formVisible={7}",
                    diagnostics,
                    hostWindow.ToInt64(),
                    NativeMethods.GetParent(hostWindow).ToInt64(),
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height,
                    form.Visible));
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

        public IntPtr HostWindowHandle
        {
            get { return _hostWindow; }
        }

        public IntPtr WorkerWindowHandle
        {
            get { return _workerWindow; }
        }

        public Rectangle Bounds
        {
            get { return _bounds; }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            WallpaperForm form = _form;
            _form = null;
            _hostWindow = IntPtr.Zero;
            _workerWindow = IntPtr.Zero;

            if (form != null)
            {
                try
                {
                    if (!form.IsDisposed)
                    {
                        form.Close();
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Closing wallpaper form failed: " + ex.Message);
                }

                try
                {
                    form.Dispose();
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Disposing wallpaper form failed: " + ex.Message);
                }
            }
        }
    }
}
