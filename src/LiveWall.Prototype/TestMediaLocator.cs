using System;
using System.Collections.Generic;
using System.IO;

namespace LiveWall.Prototype
{
    /// <summary>
    /// Prototype-only convenience: locates the downloaded Stage 1 test clip in common locations.
    /// This type will not be part of the production wallpaper library.
    /// </summary>
    internal static class TestMediaLocator
    {
        private const string TestClipName = "Big_Buck_Bunny_1080_10s_5MB.mp4";

        public static string TryFindDefaultClip()
        {
            var candidates = new List<string>();
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;

            candidates.Add(Path.Combine(baseDirectory, "test-media", TestClipName));
            candidates.Add(Path.Combine(baseDirectory, "test-assets", TestClipName));

            try
            {
                var directory = new DirectoryInfo(baseDirectory);
                for (int depth = 0; depth < 8 && directory != null; depth++)
                {
                    candidates.Add(Path.Combine(directory.FullName, "test-assets", TestClipName));
                    directory = directory.Parent;
                }
            }
            catch
            {
                // The candidate list above is still usable even if parent traversal fails.
            }

            foreach (string candidate in candidates)
            {
                try
                {
                    if (File.Exists(candidate))
                    {
                        return Path.GetFullPath(candidate);
                    }
                }
                catch
                {
                    // Try the next candidate.
                }
            }

            return string.Empty;
        }
    }
}
