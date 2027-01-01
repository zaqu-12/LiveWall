using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace LiveWall.App.Converters
{
    /// <summary>
    /// Displays small remote thumbnails in the online gallery. Full-size wallpapers are
    /// never imported through this converter; they are SHA-256 verified by the gallery service.
    /// </summary>
    public sealed class ImageUrlConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value as string;
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                Uri uri;
                if (!Uri.TryCreate(text, UriKind.Absolute, out uri)) return null;
                if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeFile) return null;
                var image = new BitmapImage();
                image.BeginInit();
                image.DecodePixelWidth = 480;
                image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                image.UriSource = uri;
                image.EndInit();
                return image;
            }
            catch
            {
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
