using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LiveWall.Stage4Harness
{
    /// <summary>
    /// Minimal loopback static-file HTTP server for testing the real HTTP download path
    /// without administrator rights or an external hosting account.
    /// </summary>
    internal sealed class LocalHttpServer : IDisposable
    {
        private readonly string _root;
        private readonly TcpListener _listener;
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private readonly Task _acceptLoop;
        private bool _disposed;

        public LocalHttpServer(string root)
        {
            _root = Path.GetFullPath(root);
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _acceptLoop = Task.Run(AcceptLoop);
        }

        public int Port { get; private set; }
        public string BaseUrl { get { return "http://127.0.0.1:" + Port; } }

        private async Task AcceptLoop()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(); }
                catch { break; }
                var ignored = Task.Run(() => Handle(client));
            }
        }

        private void Handle(TcpClient client)
        {
            using (client)
            {
                try
                {
                    NetworkStream stream = client.GetStream();
                    string requestLine;
                    using (var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true))
                    {
                        requestLine = reader.ReadLine();
                        if (string.IsNullOrEmpty(requestLine)) return;
                        while (true)
                        {
                            string header = reader.ReadLine();
                            if (string.IsNullOrEmpty(header)) break;
                        }
                    }
                    string[] parts = requestLine.Split(' ');
                    if (parts.Length < 2 || !string.Equals(parts[0], "GET", StringComparison.OrdinalIgnoreCase))
                    {
                        WriteResponse(stream, 405, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Method Not Allowed"));
                        return;
                    }
                    string rawPath = parts[1].Split('?')[0];
                    string decoded = Uri.UnescapeDataString(rawPath).TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                    string candidate = Path.GetFullPath(Path.Combine(_root, decoded));
                    string rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar.ToString()) ? _root : _root + Path.DirectorySeparatorChar;
                    if (!candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) || !File.Exists(candidate))
                    {
                        WriteResponse(stream, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not Found"));
                        return;
                    }
                    byte[] bytes = File.ReadAllBytes(candidate);
                    WriteResponse(stream, 200, ContentType(candidate), bytes);
                }
                catch
                {
                    // The test server intentionally has no error-reporting channel.
                }
            }
        }

        private static void WriteResponse(NetworkStream stream, int status, string contentType, byte[] body)
        {
            string reason = status == 200 ? "OK" : status == 404 ? "Not Found" : "Error";
            string header = "HTTP/1.1 " + status + " " + reason + "\r\n"
                + "Content-Type: " + contentType + "\r\n"
                + "Content-Length: " + body.Length + "\r\n"
                + "Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            stream.Write(headerBytes, 0, headerBytes.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private static string ContentType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".json": return "application/json; charset=utf-8";
                case ".html": return "text/html; charset=utf-8";
                case ".zip": return "application/zip";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".png": return "image/png";
                default: return "application/octet-stream";
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _cancellation.Cancel(); } catch { }
            try { _listener.Stop(); } catch { }
            try { _acceptLoop.Wait(2000); } catch { }
            _cancellation.Dispose();
        }
    }
}
