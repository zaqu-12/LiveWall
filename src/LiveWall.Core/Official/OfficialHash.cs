using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace LiveWall.Core.Official
{
    public static class OfficialHash
    {
        public static string ComputeFileSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                return ToHex(sha.ComputeHash(stream));
            }
        }

        public static string ComputeBytesSha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                return ToHex(sha.ComputeHash(bytes ?? new byte[0]));
            }
        }

        public static string ToHex(byte[] hash)
        {
            return string.Concat(hash.Select(b => b.ToString("x2")));
        }
    }
}
