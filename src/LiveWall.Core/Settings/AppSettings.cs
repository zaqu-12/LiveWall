using System.Collections.Generic;
using System.Runtime.Serialization;

namespace LiveWall.Core.Settings
{
    public enum ThemeMode
    {
        Dark = 0,
        System = 1,
        Light = 2
    }

    [DataContract]
    public sealed class AppSettings
    {
        [DataMember(Name = "theme")]
        public string Theme { get; set; }

        [DataMember(Name = "fullscreenPauseMode")]
        public string FullscreenPauseModeName { get; set; }

        [DataMember(Name = "displays")]
        public List<DisplaySettings> Displays { get; set; }

        [DataMember(Name = "selectedDisplayId")]
        public string SelectedDisplayId { get; set; }

        [DataMember(Name = "officialFeedUrl")]
        public string OfficialFeedUrl { get; set; }

        [DataMember(Name = "useBuiltinOfficialFeed")]
        public bool UseBuiltinOfficialFeed { get; set; }

        public AppSettings()
        {
            Theme = "Dark";
            FullscreenPauseModeName = "AffectedDisplay";
            Displays = new List<DisplaySettings>();
            SelectedDisplayId = string.Empty;
            OfficialFeedUrl = string.Empty;
            UseBuiltinOfficialFeed = false;
        }
    }
}
