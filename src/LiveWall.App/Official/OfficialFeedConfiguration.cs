using System;
using System.IO;
using System.Text;

namespace LiveWall.App.Official
{
    /// <summary>
    /// Resolves the bundled static feed and the optional public online feed configured in
    /// OfficialFeed/official-source.txt. Keeping the public URL in a data file lets the same
    /// verified application binary fall back to the bundled directory when the network is down.
    /// </summary>
    internal static class OfficialFeedConfiguration
    {
        public static string BundledFeedPath
        {
            get
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OfficialFeed", "feed.json");
            }
        }

        public static string DefaultRemoteFeedUrl
        {
            get
            {
                try
                {
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OfficialFeed", "official-source.txt");
                    if (!File.Exists(path)) return string.Empty;
                    foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        string line = (raw ?? string.Empty).Trim().TrimStart('\uFEFF');
                        if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                        Uri uri;
                        if (!Uri.TryCreate(line, UriKind.Absolute, out uri)) return string.Empty;
                        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return string.Empty;
                        return uri.AbsoluteUri;
                    }
                    return string.Empty;
                }
                catch
                {
                    return string.Empty;
                }
            }
        }
    }
}
