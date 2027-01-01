using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using LiveWall.Core.Models;

namespace LiveWall.Core.Importing
{
    internal static class MediaMetadataReader
    {
        private const int ThumbnailWidth = 480;
        private const int ThumbnailHeight = 270;

        public static MediaInfo Read(string filePath, MediaKind kind, string thumbnailPath)
        {
            return kind == MediaKind.Video
                ? ReadVideo(filePath, thumbnailPath)
                : ReadImageOrGif(filePath, kind, thumbnailPath);
        }

        private static MediaInfo ReadImageOrGif(string filePath, MediaKind kind, string thumbnailPath)
        {
            try
            {
                using (Image image = Image.FromFile(filePath))
                {
                    var info = new MediaInfo { Width = image.Width, Height = image.Height };
                    if (kind == MediaKind.Gif)
                    {
                        try
                        {
                            int frameCount = image.GetFrameCount(FrameDimension.Time);
                            if (frameCount > 1)
                            {
                                long totalMs = 0;
                                PropertyItem delayProperty = image.GetPropertyItem(0x5100);
                                if (delayProperty != null && delayProperty.Value != null)
                                {
                                    int storedDelays = delayProperty.Value.Length / 4;
                                    for (int i = 0; i < frameCount && i < storedDelays; i++)
                                    {
                                        int delayHundredths = BitConverter.ToInt32(delayProperty.Value, i * 4);
                                        totalMs += (delayHundredths > 0 ? delayHundredths : 10) * 10L;
                                    }
                                }
                                info.DurationMs = totalMs;
                            }
                            image.SelectActiveFrame(FrameDimension.Time, 0);
                        }
                        catch
                        {
                            info.DurationMs = 0;
                        }
                    }

                    using (Bitmap thumbnail = CreateCoverBitmap(image, ThumbnailWidth, ThumbnailHeight))
                    {
                        thumbnail.Save(thumbnailPath, GetJpegCodec(), CreateJpegParameters());
                    }
                    return info;
                }
            }
            catch (Exception ex)
            {
                try { if (File.Exists(thumbnailPath)) File.Delete(thumbnailPath); } catch { }
                throw new InvalidOperationException("无法解析图片或 GIF 文件。", ex);
            }
        }

        private static MediaInfo ReadVideo(string filePath, string thumbnailPath)
        {
            int width;
            int height;
            double frameRate;
            long durationMs;
            ShellMediaHelper.ReadVideoMetadata(filePath, out width, out height, out frameRate, out durationMs);
            if ((width <= 0 || height <= 0 || frameRate <= 0 || durationMs <= 0)
                && filePath.EndsWith(".webm", StringComparison.OrdinalIgnoreCase))
            {
                int webmWidth;
                int webmHeight;
                double webmFrameRate;
                long webmDurationMs;
                if (WebmMetadataReader.TryRead(filePath, out webmWidth, out webmHeight, out webmFrameRate, out webmDurationMs))
                {
                    if (width <= 0) width = webmWidth;
                    if (height <= 0) height = webmHeight;
                    if (frameRate <= 0) frameRate = webmFrameRate;
                    if (durationMs <= 0) durationMs = webmDurationMs;
                    AppLog.Info("WebM container metadata used for '" + filePath + "': "
                        + width + "x" + height + " @ " + frameRate.ToString("0.##") + " fps, " + durationMs + " ms.");
                }
            }

            bool thumbnailSaved = false;
            Bitmap shellThumbnail = ShellMediaHelper.TryGetVideoThumbnail(filePath, ThumbnailWidth, ThumbnailHeight);
            if (shellThumbnail != null)
            {
                try
                {
                    using (shellThumbnail)
                    using (Bitmap thumbnail = CreateCoverBitmap(shellThumbnail, ThumbnailWidth, ThumbnailHeight))
                    {
                        thumbnail.Save(thumbnailPath, GetJpegCodec(), CreateJpegParameters());
                        thumbnailSaved = true;
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Video thumbnail post-processing failed for '" + filePath + "': " + ex.Message);
                }
            }

            if (!thumbnailSaved && width == 0 && durationMs == 0)
            {
                try { if (File.Exists(thumbnailPath)) File.Delete(thumbnailPath); } catch { }
                throw new InvalidOperationException("无法解析视频文件。");
            }

            if (!thumbnailSaved)
            {
                using (Bitmap placeholder = CreateVideoPlaceholder())
                {
                    placeholder.Save(thumbnailPath, GetJpegCodec(), CreateJpegParameters());
                }
            }

            return new MediaInfo
            {
                Width = Math.Max(0, width),
                Height = Math.Max(0, height),
                FrameRate = frameRate,
                DurationMs = Math.Max(0, durationMs)
            };
        }

        private static Bitmap CreateCoverBitmap(Image source, int targetWidth, int targetHeight)
        {
            var result = new Bitmap(targetWidth, targetHeight, PixelFormat.Format24bppRgb);
            using (Graphics graphics = Graphics.FromImage(result))
            {
                graphics.Clear(Color.FromArgb(14, 22, 34));
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.CompositingQuality = CompositingQuality.HighQuality;

                double scale = Math.Max((double)targetWidth / source.Width, (double)targetHeight / source.Height);
                int drawWidth = (int)Math.Ceiling(source.Width * scale);
                int drawHeight = (int)Math.Ceiling(source.Height * scale);
                int x = (targetWidth - drawWidth) / 2;
                int y = (targetHeight - drawHeight) / 2;
                graphics.DrawImage(source, new Rectangle(x, y, drawWidth, drawHeight));
            }
            return result;
        }

        private static Bitmap CreateVideoPlaceholder()
        {
            var result = new Bitmap(ThumbnailWidth, ThumbnailHeight, PixelFormat.Format24bppRgb);
            using (Graphics graphics = Graphics.FromImage(result))
            {
                graphics.Clear(Color.FromArgb(10, 17, 28));
                using (var gradient = new LinearGradientBrush(
                    new Rectangle(0, 0, ThumbnailWidth, ThumbnailHeight),
                    Color.FromArgb(24, 50, 82),
                    Color.FromArgb(9, 15, 25),
                    140f))
                {
                    graphics.FillRectangle(gradient, 0, 0, ThumbnailWidth, ThumbnailHeight);
                }
                using (var circle = new SolidBrush(Color.FromArgb(64, 130, 255)))
                {
                    graphics.FillEllipse(circle, ThumbnailWidth / 2 - 35, ThumbnailHeight / 2 - 35, 70, 70);
                }
                using (var triangle = new SolidBrush(Color.White))
                {
                    PointF[] points =
                    {
                        new PointF(ThumbnailWidth / 2 - 8, ThumbnailHeight / 2 - 17),
                        new PointF(ThumbnailWidth / 2 - 8, ThumbnailHeight / 2 + 17),
                        new PointF(ThumbnailWidth / 2 + 20, ThumbnailHeight / 2)
                    };
                    graphics.FillPolygon(triangle, points);
                }
            }
            return result;
        }

        private static ImageCodecInfo GetJpegCodec()
        {
            return ImageCodecInfo.GetImageEncoders().First(codec => codec.MimeType == "image/jpeg");
        }

        private static EncoderParameters CreateJpegParameters()
        {
            var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(Encoder.Quality, 88L);
            return parameters;
        }
    }
}
