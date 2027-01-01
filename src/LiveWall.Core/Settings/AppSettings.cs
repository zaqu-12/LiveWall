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

        public AppSettings()
        {
            Theme = "Dark";
        }
    }
}
