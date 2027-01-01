using System;
using System.IO;
using System.Text;
using System.Threading;

namespace LiveWall.Prototype.Diagnostics
{
    internal static class AppLog
    {
        private static readonly object SyncRoot = new object();
        private static StreamWriter _writer;

        public static string LogDirectory { get; private set; }
        public static string LogFilePath { get; private set; }

        public static void Initialize(string directory)
        {
            lock (SyncRoot)
            {
                try
                {
                    LogDirectory = string.IsNullOrWhiteSpace(directory)
                        ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs")
                        : Path.GetFullPath(directory);
                    Directory.CreateDirectory(LogDirectory);
                    LogFilePath = Path.Combine(LogDirectory, "livewall-prototype.log");

                    if (_writer != null)
                    {
                        try { _writer.Dispose(); } catch { }
                        _writer = null;
                    }

                    var stream = new FileStream(LogFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
                }
                catch
                {
                    _writer = null;
                }
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Warn(string message)
        {
            Write("WARN", message, null);
        }

        public static void Error(string message, Exception exception = null)
        {
            Write("ERROR", message, exception);
        }

        public static void Shutdown()
        {
            lock (SyncRoot)
            {
                if (_writer != null)
                {
                    try { _writer.Flush(); } catch { }
                    try { _writer.Dispose(); } catch { }
                    _writer = null;
                }
            }
        }

        private static void Write(string level, string message, Exception exception)
        {
            string line = string.Format(
                "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] [T{2}] {3}",
                DateTime.Now,
                level,
                Thread.CurrentThread.ManagedThreadId,
                message);

            if (exception != null)
            {
                line += Environment.NewLine + exception;
            }

            lock (SyncRoot)
            {
                if (_writer != null)
                {
                    try { _writer.WriteLine(line); } catch { }
                }
            }

            System.Diagnostics.Debug.WriteLine(line);
        }
    }
}
