using System;
using System.Runtime.Serialization;
using LiveWall.Core.Models;

namespace LiveWall.Core.Settings
{
    [DataContract]
    public sealed class DisplaySettings
    {
        public DisplaySettings()
        {
            MonitorId = string.Empty;
            WallpaperId = string.Empty;
            PlaylistId = string.Empty;
            ScaleModeName = WallpaperScaleMode.Fill.ToString();
            Speed = 1.0;
            RotationOrderName = RotationOrder.Sequential.ToString();
            DailyTimes = string.Empty;
        }

        [DataMember(Name = "monitorId")]
        public string MonitorId { get; set; }

        [DataMember(Name = "wallpaperId")]
        public string WallpaperId { get; set; }

        [DataMember(Name = "playlistId")]
        public string PlaylistId { get; set; }

        [DataMember(Name = "scaleMode")]
        public string ScaleModeName { get; set; }

        [DataMember(Name = "speed")]
        public double Speed { get; set; }

        [DataMember(Name = "rotationIntervalMinutes")]
        public int RotationIntervalMinutes { get; set; }

        [DataMember(Name = "dailyTimes")]
        public string DailyTimes { get; set; }

        [DataMember(Name = "rotationOrder")]
        public string RotationOrderName { get; set; }

        [DataMember(Name = "playbackStopped")]
        public bool PlaybackStopped { get; set; }

        public WallpaperScaleMode ScaleMode
        {
            get
            {
                WallpaperScaleMode mode;
                return Enum.TryParse(ScaleModeName, true, out mode) ? mode : WallpaperScaleMode.Fill;
            }
            set { ScaleModeName = value.ToString(); }
        }

        public RotationOrder RotationOrder
        {
            get
            {
                RotationOrder order;
                return Enum.TryParse(RotationOrderName, true, out order) ? order : RotationOrder.Sequential;
            }
            set { RotationOrderName = value.ToString(); }
        }

        public bool RotationEnabled
        {
            get { return RotationIntervalMinutes > 0 || !string.IsNullOrWhiteSpace(DailyTimes); }
        }

        public void Normalize()
        {
            WallpaperId = WallpaperId ?? string.Empty;
            PlaylistId = PlaylistId ?? string.Empty;
            DailyTimes = DailyTimes ?? string.Empty;
            WallpaperScaleMode scale;
            if (!Enum.TryParse(ScaleModeName, true, out scale)) ScaleModeName = WallpaperScaleMode.Fill.ToString();
            else ScaleModeName = scale.ToString();
            RotationOrder order;
            if (!Enum.TryParse(RotationOrderName, true, out order)) RotationOrderName = RotationOrder.Sequential.ToString();
            else RotationOrderName = order.ToString();
            if (double.IsNaN(Speed) || double.IsInfinity(Speed)) Speed = 1.0;
            Speed = Math.Max(0.25, Math.Min(3.0, Speed));
            RotationIntervalMinutes = Math.Max(0, Math.Min(1440, RotationIntervalMinutes));
        }
    }
}
