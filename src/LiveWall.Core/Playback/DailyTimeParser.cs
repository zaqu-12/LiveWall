using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace LiveWall.Core.Playback
{
    /// <summary>Parses one or more daily wall-clock times such as "08:00, 20:30".</summary>
    public static class DailyTimeParser
    {
        private static readonly Regex TimePattern = new Regex(@"^([01]?\d|2[0-3]):([0-5]\d)$", RegexOptions.CultureInvariant);

        public static bool TryParse(string input, out List<TimeSpan> times, out string error)
        {
            times = new List<TimeSpan>();
            error = null;
            if (string.IsNullOrWhiteSpace(input)) return true;

            string[] parts = input.Split(new[] { ',', '，', ';', '；', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                Match match = TimePattern.Match(part.Trim());
                if (!match.Success)
                {
                    times.Clear();
                    error = "每日时刻格式应为 HH:mm，例如 08:00 或 20:30；多个时刻用逗号分隔。";
                    return false;
                }
                int hours = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                int minutes = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                times.Add(new TimeSpan(hours, minutes, 0));
            }
            times = times.Distinct().OrderBy(t => t).ToList();
            return true;
        }

        public static string Format(IEnumerable<TimeSpan> times)
        {
            if (times == null) return string.Empty;
            return string.Join(", ", times.Distinct().OrderBy(t => t)
                .Select(t => t.ToString(@"hh\:mm", CultureInfo.InvariantCulture)));
        }
    }
}
