using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace LiveWall.Core.Importing
{
    internal static class ShellMediaHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE
        {
            public int cx;
            public int cy;
        }

        [Flags]
        private enum SIIGBF
        {
            ResizeToFit = 0x00000000,
            BiggerSizeOk = 0x00000001,
            MemoryOnly = 0x00000002,
            IconOnly = 0x00000004,
            ThumbnailOnly = 0x00000008,
            InCacheOnly = 0x00000010,
            CropToSquare = 0x00000020,
            WideThumbnails = 0x00000040,
            IconBackground = 0x00000080,
            ScaleUp = 0x00000100
        }

        [ComImport]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage([In] SIZE size, [In] SIIGBF flags, out IntPtr phbm);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(
            string path,
            IntPtr pbc,
            ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        public static Bitmap TryGetVideoThumbnail(string filePath, int width, int height)
        {
            IShellItemImageFactory factory = null;
            IntPtr hBitmap = IntPtr.Zero;
            try
            {
                Guid iid = typeof(IShellItemImageFactory).GUID;
                SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out factory);
                if (factory == null) return null;

                var size = new SIZE { cx = width, cy = height };
                int hr = factory.GetImage(size, SIIGBF.ThumbnailOnly | SIIGBF.BiggerSizeOk, out hBitmap);
                if (hr < 0 || hBitmap == IntPtr.Zero)
                {
                    if (hBitmap != IntPtr.Zero)
                    {
                        DeleteObject(hBitmap);
                        hBitmap = IntPtr.Zero;
                    }
                    hr = factory.GetImage(size, SIIGBF.ThumbnailOnly, out hBitmap);
                }

                if (hr < 0 || hBitmap == IntPtr.Zero)
                {
                    if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                    return null;
                }

                try
                {
                    using (Image source = Image.FromHbitmap(hBitmap))
                    {
                        return new Bitmap(source);
                    }
                }
                finally
                {
                    DeleteObject(hBitmap);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Shell thumbnail failed for '" + filePath + "': " + ex.Message);
                return null;
            }
            finally
            {
                if (factory != null)
                {
                    try { Marshal.ReleaseComObject(factory); } catch { }
                }
            }
        }

        public static void ReadVideoMetadata(string filePath, out int width, out int height, out double frameRate, out long durationMs)
        {
            width = 0;
            height = 0;
            frameRate = 0;
            durationMs = 0;

            object shell = null;
            object folder = null;
            object item = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType == null) return;
                shell = Activator.CreateInstance(shellType);
                dynamic shellObject = shell;
                folder = shellObject.Namespace(Path.GetDirectoryName(filePath));
                if (folder == null) return;
                dynamic folderObject = folder;
                item = folderObject.ParseName(Path.GetFileName(filePath));
                if (item == null) return;
                dynamic itemObject = item;

                width = (int)Math.Round(ToDouble(GetProperty(itemObject, "System.Video.FrameWidth")));
                height = (int)Math.Round(ToDouble(GetProperty(itemObject, "System.Video.FrameHeight")));
                // Windows exposes System.Video.FrameRate in thousandths of a frame per second
                // (for example 60000 for a 60 fps clip).
                frameRate = ToDouble(GetProperty(itemObject, "System.Video.FrameRate")) / 1000.0;
                durationMs = ParseDurationMs(GetProperty(itemObject, "System.Media.Duration"));
            }
            catch (Exception ex)
            {
                AppLog.Warn("Shell video metadata failed for '" + filePath + "': " + ex.Message);
            }
            finally
            {
                ReleaseComObject(item);
                ReleaseComObject(folder);
                ReleaseComObject(shell);
            }
        }

        private static object GetProperty(dynamic item, string propertyName)
        {
            try
            {
                return item.ExtendedProperty(propertyName);
            }
            catch
            {
                return null;
            }
        }

        private static void ReleaseComObject(object value)
        {
            if (value == null) return;
            try
            {
                if (Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
            }
            catch
            {
                // COM cleanup must never break an import.
            }
        }

        private static double ToDouble(object value)
        {
            if (value == null) return 0;
            if (value is string)
            {
                double parsed;
                if (double.TryParse((string)value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)) return parsed;
                if (double.TryParse((string)value, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed)) return parsed;
                return 0;
            }
            try
            {
                return Convert.ToDouble(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return 0;
            }
        }

        private static long ParseDurationMs(object value)
        {
            if (value == null) return 0;
            if (value is string)
            {
                string text = (string)value;
                TimeSpan time;
                if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out time)) return (long)time.TotalMilliseconds;
                double numeric;
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out numeric))
                    return (long)Math.Round(numeric / 10000.0);
                return 0;
            }
            try
            {
                double raw = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return (long)Math.Round(raw / 10000.0);
            }
            catch
            {
                return 0;
            }
        }
    }
}
