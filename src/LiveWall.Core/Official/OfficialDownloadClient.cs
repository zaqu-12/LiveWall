using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LiveWall.Core.Official
{
    /// <summary>
    /// Small HTTP/file download layer used by the static feed, cover images and official packages.
    /// No credentials, telemetry or backend service are involved.
    /// </summary>
    public sealed class OfficialDownloadClient
    {
        private static readonly Lazy<HttpClient> SharedClient = new Lazy<HttpClient>(CreateHttpClient);

        public async Task<string> ReadStringAsync(Uri source, int maxBytes, TimeSpan timeout, CancellationToken cancellationToken)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (maxBytes <= 0) throw new ArgumentOutOfRangeException("maxBytes");
            using (var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                if (timeout > TimeSpan.Zero) timeoutSource.CancelAfter(timeout);
                byte[] bytes;
                if (source.IsFile)
                {
                    string path = source.LocalPath;
                    if (!File.Exists(path)) throw new FileNotFoundException("找不到本地更新源文件：" + path, path);
                    var info = new FileInfo(path);
                    if (info.Length > maxBytes) throw new InvalidDataException("更新源文件超过允许的大小。");
                    bytes = await ReadFileBytesAsync(path, timeoutSource.Token);
                }
                else
                {
                    using (HttpResponseMessage response = await SharedClient.Value.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token))
                    {
                        EnsureSuccess(response, source);
                        if (response.Content.Headers.ContentLength.HasValue && response.Content.Headers.ContentLength.Value > maxBytes)
                        {
                            throw new InvalidDataException("更新源文件超过允许的大小。");
                        }
                        using (Stream stream = await response.Content.ReadAsStreamAsync())
                        using (var memory = new MemoryStream())
                        {
                            byte[] buffer = new byte[32768];
                            while (true)
                            {
                                int read = await stream.ReadAsync(buffer, 0, buffer.Length, timeoutSource.Token);
                                if (read <= 0) break;
                                if (memory.Length + read > maxBytes) throw new InvalidDataException("更新源文件超过允许的大小。");
                                memory.Write(buffer, 0, read);
                            }
                            bytes = memory.ToArray();
                        }
                    }
                }
                return Encoding.UTF8.GetString(bytes);
            }
        }

        public async Task DownloadToFileAsync(
            Uri source,
            string destination,
            long expectedSize,
            long maximumSize,
            Action<long, long> progress,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (string.IsNullOrWhiteSpace(destination)) throw new ArgumentException("下载目标路径为空。", "destination");
            string directory = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            using (var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                if (timeout > TimeSpan.Zero) timeoutSource.CancelAfter(timeout);
                try
                {
                    if (source.IsFile)
                    {
                        string path = source.LocalPath;
                        if (!File.Exists(path)) throw new FileNotFoundException("找不到本地壁纸包：" + path, path);
                        using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, true))
                        using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None, 131072, true))
                        {
                            await CopyWithProgressAsync(input, output, expectedSize, maximumSize, progress, timeoutSource.Token);
                        }
                    }
                    else
                    {
                        using (HttpResponseMessage response = await SharedClient.Value.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token))
                        {
                            EnsureSuccess(response, source);
                            using (Stream input = await response.Content.ReadAsStreamAsync())
                            using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None, 131072, true))
                            {
                                await CopyWithProgressAsync(input, output, expectedSize, maximumSize, progress, timeoutSource.Token);
                            }
                        }
                    }
                }
                catch
                {
                    try { if (File.Exists(destination)) File.Delete(destination); } catch { }
                    throw;
                }
            }
        }

        private static async Task CopyWithProgressAsync(
            Stream input,
            Stream output,
            long expectedSize,
            long maximumSize,
            Action<long, long> progress,
            CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[131072];
            long total = 0;
            DateTime lastReport = DateTime.MinValue;
            while (true)
            {
                int read = await input.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                if (read <= 0) break;
                total += read;
                if (total > maximumSize)
                {
                    throw new InvalidDataException("下载内容超过壁纸包允许的最大大小。");
                }
                await output.WriteAsync(buffer, 0, read, cancellationToken);
                DateTime now = DateTime.UtcNow;
                if (progress != null && ((now - lastReport).TotalMilliseconds >= 120 || total == expectedSize))
                {
                    lastReport = now;
                    progress(total, expectedSize);
                }
            }
            await output.FlushAsync(cancellationToken);
            if (progress != null) progress(total, expectedSize);
        }

        private static async Task<byte[]> ReadFileBytesAsync(string path, CancellationToken cancellationToken)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 32768, true))
            using (var memory = new MemoryStream())
            {
                byte[] buffer = new byte[32768];
                while (true)
                {
                    int read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                    if (read <= 0) break;
                    memory.Write(buffer, 0, read);
                }
                return memory.ToArray();
            }
        }

        private static void EnsureSuccess(HttpResponseMessage response, Uri source)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException("下载失败：服务器返回 HTTP " + (int)response.StatusCode + "（" + source.Host + "）。");
            }
        }

        private static HttpClient CreateHttpClient()
        {
            try
            {
                ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
            }
            catch
            {
                // The platform may already have a suitable default.
            }
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            var client = new HttpClient(handler);
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("LiveWall/1.0");
            return client;
        }
    }
}
