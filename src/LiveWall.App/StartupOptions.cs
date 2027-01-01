using System;
using System.IO;

namespace LiveWall.App
{
    internal sealed class StartupOptions
    {
        public string DataDirectory { get; private set; }
        public bool AutoStart { get; private set; }

        public static StartupOptions Parse(string[] args)
        {
            var options = new StartupOptions();
            if (args == null) return options;
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i] ?? string.Empty;
                if (string.Equals(argument, "--data-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    options.DataDirectory = Path.GetFullPath(args[++i]);
                }
                else if (argument.StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
                {
                    options.DataDirectory = Path.GetFullPath(argument.Substring("--data-dir=".Length));
                }
                else if (string.Equals(argument, "--autostart", StringComparison.OrdinalIgnoreCase))
                {
                    options.AutoStart = true;
                }
            }
            return options;
        }
    }
}
