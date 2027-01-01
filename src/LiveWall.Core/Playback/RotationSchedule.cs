using System;
using System.Collections.Generic;
using System.Linq;

namespace LiveWall.Core.Playback
{
    public enum RotationTrigger
    {
        None = 0,
        Interval = 1,
        Daily = 2
    }

    /// <summary>
    /// Pure per-display rotation timing logic. An interval due at the same tick as
    /// a daily time is ignored because the daily trigger resets the interval timer,
    /// which prevents switching twice in the same minute.
    /// </summary>
    public sealed class RotationSchedule
    {
        private readonly List<TimeSpan> _dailyTimes;
        private DateTime? _nextIntervalAt;
        private DateTime? _nextDailyAt;

        public RotationSchedule(int intervalMinutes, IEnumerable<TimeSpan> dailyTimes)
        {
            IntervalMinutes = Math.Max(0, Math.Min(1440, intervalMinutes));
            _dailyTimes = (dailyTimes ?? Enumerable.Empty<TimeSpan>())
                .Where(t => t >= TimeSpan.Zero && t < TimeSpan.FromDays(1))
                .Distinct()
                .OrderBy(t => t)
                .ToList();
        }

        public int IntervalMinutes { get; private set; }
        public IReadOnlyList<TimeSpan> DailyTimes { get { return _dailyTimes; } }
        public bool IsEnabled { get { return IntervalMinutes > 0 || _dailyTimes.Count > 0; } }
        public DateTime? NextIntervalAt { get { return _nextIntervalAt; } }
        public DateTime? NextDailyAt { get { return _nextDailyAt; } }

        public DateTime? NextSwitchAt
        {
            get
            {
                if (_nextIntervalAt.HasValue && _nextDailyAt.HasValue)
                {
                    return _nextIntervalAt.Value <= _nextDailyAt.Value ? _nextIntervalAt.Value : _nextDailyAt.Value;
                }
                return _nextIntervalAt ?? _nextDailyAt;
            }
        }

        public void Reset(DateTime now)
        {
            _nextIntervalAt = IntervalMinutes > 0 ? now.AddMinutes(IntervalMinutes) : (DateTime?)null;
            _nextDailyAt = NextDailyAfter(now);
        }

        /// <summary>
        /// Evaluates due work. While paused no trigger is consumed; after resume an
        /// overdue time fires once and the cursor advances from the current time.
        /// </summary>
        public RotationTrigger Tick(DateTime now, bool paused)
        {
            if (paused || !IsEnabled) return RotationTrigger.None;

            bool dailyDue = _nextDailyAt.HasValue && now >= _nextDailyAt.Value;
            bool intervalDue = _nextIntervalAt.HasValue && now >= _nextIntervalAt.Value;
            if (dailyDue)
            {
                _nextDailyAt = NextDailyAfter(now);
                if (IntervalMinutes > 0) _nextIntervalAt = now.AddMinutes(IntervalMinutes);
                return RotationTrigger.Daily;
            }
            if (intervalDue)
            {
                _nextIntervalAt = now.AddMinutes(IntervalMinutes);
                return RotationTrigger.Interval;
            }
            return RotationTrigger.None;
        }

        private DateTime? NextDailyAfter(DateTime now)
        {
            if (_dailyTimes.Count == 0) return null;
            DateTime? next = null;
            foreach (TimeSpan time in _dailyTimes)
            {
                DateTime candidate = now.Date + time;
                if (candidate <= now) candidate = candidate.AddDays(1);
                if (!next.HasValue || candidate < next.Value) next = candidate;
            }
            return next;
        }
    }
}
