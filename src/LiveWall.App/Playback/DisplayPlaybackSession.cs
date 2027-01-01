using System;
using LibVLCSharp.Shared;
using LiveWall.App.Desktop;
using LiveWall.Core.Models;
using LiveWall.Core.Playback;
using LiveWall.Core.Settings;

namespace LiveWall.App.Playback
{
    internal sealed class DisplayPlaybackSession
    {
        public DisplayPlaybackSession(DisplayDescriptor display, DisplaySettings settings)
        {
            Display = display;
            Settings = settings;
        }

        public DisplayDescriptor Display;
        public DisplaySettings Settings;
        public WallpaperItem CurrentItem;
        public string CurrentPath;
        public LibVLC LibVlc;
        public MediaPlayer MediaPlayer;
        public Media Media;
        public IWallpaperHost Host;
        public RotationSchedule Schedule;
        public bool IsAutoPaused;
        public bool IsPaused;
        public bool Reattaching;
        public DateTime LastReattachAttemptUtc = DateTime.MinValue;
        public DateTime LastProgressLogUtc = DateTime.MinValue;
        public VLCState LastLoggedState = VLCState.NothingSpecial;

        public bool HasMedia
        {
            get { return Host != null || MediaPlayer != null || Media != null || LibVlc != null; }
        }
    }
}
