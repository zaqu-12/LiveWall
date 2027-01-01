using System;
using System.IO;

namespace LiveWall.Prototype
{
    public sealed class StartupOptions
    {
        public string VideoPath { get; private set; }
        public bool AutoPlay { get; private set; }
        // Test-only switch: keep the control window visible when playback starts.
        // Normal launches must not pass this option, so the window still hides to the tray.
        public bool KeepWindowVisible { get; private set; }
        public string LogDirectory { get; private set; }

        public static StartupOptions Parse(string[] args)
        {
            var options = new StartupOptions();
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (string.Equals(arg, "--autoplay", StringComparison.OrdinalIgnoreCase))
                    {
                        options.AutoPlay = true;
                    }
                    else if (string.Equals(arg, "--keep-window-visible", StringComparison.OrdinalIgnoreCase))
                    {
                        options.KeepWindowVisible = true;
                    }
                    else if (string.Equals(arg, "--video", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        options.VideoPath = args[++i];
                    }
                    else if (string.Equals(arg, "--log-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        options.LogDirectory = args[++i];
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(options.LogDirectory))
            {
                options.LogDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            }

            return options;
        }
    }
}
