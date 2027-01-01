using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using LiveWall.App.Desktop;
using LiveWall.App.Displays;
using LiveWall.Core;
using LiveWall.Core.Models;
using LiveWall.Core.Playback;
using LiveWall.Core.Services;
using LiveWall.Core.Settings;

namespace LiveWall.App.Playback
{
    /// <summary>
    /// Coordinates one independent playback session per connected display. It owns
    /// per-display media, scaling/speed, rotation schedules and full-screen auto-pause.
    /// </summary>
    internal sealed class WallpaperPlaybackService : IDisposable
    {
        private readonly DispatcherTimer _timer;
        private readonly Dictionary<string, DisplayPlaybackSession> _sessions =
            new Dictionary<string, DisplayPlaybackSession>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RetiredPlayback> _retiredPlaybacks = new List<RetiredPlayback>();
        private readonly LibraryService _library;
        private readonly SettingsService _settings;
        private readonly FullscreenDetector _fullscreenDetector = new FullscreenDetector();
        private readonly Random _random = new Random();
        private List<DisplayDescriptor> _displays = new List<DisplayDescriptor>();
        private bool _manualPaused;
        private bool _coreInitialized;
        private bool _disposed;
        private bool _initialized;
        private DateTime _lastFullscreenCheckUtc = DateTime.MinValue;

        public WallpaperPlaybackService(Dispatcher dispatcher, LibraryService library, SettingsService settings)
        {
            _library = library;
            _settings = settings;
            _timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(750)
            };
            _timer.Tick += Timer_Tick;
            _library.PlaylistsChanged += Library_PlaylistsChanged;
        }

        public event EventHandler StateChanged;

        public bool IsManuallyPaused { get { return _manualPaused; } }
        public int ReattachCount { get; private set; }
        public IReadOnlyList<DisplayDescriptor> Displays { get { return _displays; } }
        public bool HasActiveSessions { get { return _sessions.Values.Any(s => s.CurrentItem != null); } }

        public bool IsPaused(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            return session != null && session.IsPaused;
        }

        public bool IsAnyAutoPaused
        {
            get { return _sessions.Values.Any(s => s.CurrentItem != null && s.IsAutoPaused); }
        }

        public IReadOnlyList<string> ActiveDisplayIds
        {
            get
            {
                return _sessions.Values
                    .Where(s => s.CurrentItem != null)
                    .Select(s => s.Display.Id)
                    .ToList();
            }
        }

        public void Initialize(IReadOnlyList<DisplayDescriptor> displays)
        {
            if (_disposed) throw new ObjectDisposedException("WallpaperPlaybackService");
            if (_initialized) throw new InvalidOperationException("播放服务已经初始化。");
            _initialized = true;
            RefreshDisplays(displays);
            _timer.Start();
        }

        public void RefreshDisplays(IEnumerable<DisplayDescriptor> displays)
        {
            if (_disposed) return;
            var ordered = (displays ?? Enumerable.Empty<DisplayDescriptor>())
                .Where(d => d != null && d.IsValid)
                .GroupBy(d => d.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderByDescending(d => d.IsPrimary)
                .ThenBy(d => d.X)
                .ThenBy(d => d.Y)
                .ThenBy(d => d.DeviceName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            bool changed = false;
            bool createdSettings = false;

            var ids = new HashSet<string>(ordered.Select(d => d.Id), StringComparer.OrdinalIgnoreCase);
            foreach (DisplayPlaybackSession session in _sessions.Values.Where(s => !ids.Contains(s.Display.Id)).ToList())
            {
                RemoveSessionObjects(session);
                _sessions.Remove(session.Display.Id);
                changed = true;
                AppLog.Info("Display disconnected; saved assignment kept: " + session.Display.Label);
            }

            var newSessions = new List<DisplayPlaybackSession>();
            foreach (DisplayDescriptor display in ordered)
            {
                DisplayPlaybackSession session;
                if (!_sessions.TryGetValue(display.Id, out session))
                {
                    if (_settings.FindDisplay(display.Id) == null) createdSettings = true;
                    DisplaySettings settings = _settings.GetDisplay(display.Id);
                    session = new DisplayPlaybackSession(display, settings);
                    _sessions.Add(display.Id, session);
                    newSessions.Add(session);
                    changed = true;
                }
                else
                {
                    bool geometryChanged = session.Display.X != display.X
                        || session.Display.Y != display.Y
                        || session.Display.Width != display.Width
                        || session.Display.Height != display.Height;
                    session.Display = display;
                    if (geometryChanged)
                    {
                        changed = true;
                        if (session.CurrentItem != null) RebuildSessionForGeometry(session);
                    }
                }
            }

            _displays = ordered;
            if (createdSettings) _settings.Save();
            foreach (DisplayPlaybackSession session in newSessions) RestoreDisplaySession(session);
            if (_manualPaused && !HasActiveSessions) _manualPaused = false;
            if (changed) RaiseStateChanged();
        }

        public DisplayDescriptor FindDisplay(string displayId)
        {
            return _displays.FirstOrDefault(d => string.Equals(d.Id, displayId, StringComparison.OrdinalIgnoreCase));
        }

        public WallpaperItem GetCurrentItem(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            return session == null ? null : session.CurrentItem;
        }

        public DateTime? GetNextSwitchAt(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            return session == null || session.Schedule == null ? (DateTime?)null : session.Schedule.NextSwitchAt;
        }

        public bool HasPlaylistFor(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            return session != null && GetPlaylistItems(session.Settings.PlaylistId).Count > 0;
        }

        public bool CanAdvanceAny
        {
            get { return _sessions.Values.Any(s => GetPlaylistItems(s.Settings.PlaylistId).Count > 0); }
        }

        public int CountDisplaysShowing(string wallpaperId)
        {
            if (string.IsNullOrEmpty(wallpaperId)) return 0;
            return _sessions.Values.Count(s => s.CurrentItem != null
                && string.Equals(s.CurrentItem.Id, wallpaperId, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Manually apply a wallpaper to one display. Persists the assignment.</summary>
        public void Start(string displayId, WallpaperItem item)
        {
            if (_disposed) throw new ObjectDisposedException("WallpaperPlaybackService");
            DisplayPlaybackSession session = RequireSession(displayId);
            if (item == null) throw new ArgumentNullException("item");
            bool resumeOthers = ClearManualPauseBeforeManualAction();
            try
            {
                StartInternal(session, item, true, true);
            }
            catch
            {
                if (resumeOthers) RaiseStateChanged();
                throw;
            }
        }

        /// <summary>Stops one display, restores the Windows wallpaper and remembers the stopped state.</summary>
        public void Stop(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            if (session == null) return;
            DisposeMediaObjects(session, true);
            session.CurrentItem = null;
            session.CurrentPath = null;
            session.Schedule = null;
            session.IsAutoPaused = false;
            session.IsPaused = false;
            DisplaySettings settings = session.Settings;
            settings.WallpaperId = string.Empty;
            settings.PlaybackStopped = true;
            _settings.Save();
            if (!HasActiveSessions) _manualPaused = false;
            AppLog.Info("Stopped wallpaper on " + session.Display.Label + ".");
            RaiseStateChanged();
        }

        /// <summary>Stops every display that currently shows a wallpaper, for deletion.</summary>
        public void StopDisplaysShowing(string wallpaperId)
        {
            foreach (DisplayPlaybackSession session in _sessions.Values
                .Where(s => s.CurrentItem != null && string.Equals(s.CurrentItem.Id, wallpaperId, StringComparison.OrdinalIgnoreCase))
                .ToList())
            {
                Stop(session.Display.Id);
            }
        }

        /// <summary>Manually advances one display to the next wallpaper of its playlist.</summary>
        public bool AdvanceNow(string displayId)
        {
            if (_disposed) throw new ObjectDisposedException("WallpaperPlaybackService");
            DisplayPlaybackSession session = RequireSession(displayId);
            List<WallpaperItem> items = GetPlaylistItems(session.Settings.PlaylistId);
            if (items.Count == 0) return false;
            WallpaperItem next = PlaylistRotation.ChooseNext(items, session.CurrentItem == null ? null : session.CurrentItem.Id,
                session.Settings.RotationOrder, _random);
            if (next == null) return false;
            bool resumeOthers = ClearManualPauseBeforeManualAction();
            try
            {
                StartInternal(session, next, true, true);
            }
            catch
            {
                if (resumeOthers) RaiseStateChanged();
                throw;
            }
            return true;
        }

        /// <summary>Tray "next" advances every display that has a non-empty playlist.</summary>
        public int AdvanceAllWithPlaylists()
        {
            var targets = new List<DisplayPlaybackSession>();
            foreach (DisplayPlaybackSession session in _sessions.Values)
            {
                if (GetPlaylistItems(session.Settings.PlaylistId).Count > 0) targets.Add(session);
            }
            if (targets.Count == 0) return 0;
            bool resumeOthers = ClearManualPauseBeforeManualAction();
            int changed = 0;
            foreach (DisplayPlaybackSession session in targets)
            {
                List<WallpaperItem> items = GetPlaylistItems(session.Settings.PlaylistId);
                if (items.Count == 0) continue;
                WallpaperItem next = PlaylistRotation.ChooseNext(items,
                    session.CurrentItem == null ? null : session.CurrentItem.Id,
                    session.Settings.RotationOrder,
                    _random);
                if (next == null) continue;
                try
                {
                    StartInternal(session, next, true, true);
                    changed++;
                }
                catch (Exception ex)
                {
                    AppLog.Error("Advancing display failed: " + session.Display.Label, ex);
                }
            }
            if (changed == 0 && resumeOthers) RaiseStateChanged();
            return changed;
        }

        public void SetManualPaused(bool paused)
        {
            if (_disposed) return;
            if (paused && !HasActiveSessions) return;
            if (_manualPaused == paused) return;
            _manualPaused = paused;
            foreach (DisplayPlaybackSession session in _sessions.Values)
            {
                ApplyPauseForSession(session, false);
            }
            AppLog.Info(paused ? "All wallpapers manually paused." : "Manual pause cleared; active displays resumed unless a fullscreen app is present.");
            RaiseStateChanged();
        }

        public void RefreshFullscreenPausesNow()
        {
            if (_disposed) return;
            _lastFullscreenCheckUtc = DateTime.UtcNow;
            if (UpdateFullscreenPauses()) RaiseStateChanged();
        }

        /// <summary>Applies already-saved scale and speed values to the live session.</summary>
        public void ApplyVisualSettings(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            if (session == null || session.CurrentItem == null) return;
            DisplaySettings ds = session.Settings;
            ds.Normalize();
            AppLog.Info("Display visual settings updated: " + session.Display.Label + "; scale=" + ds.ScaleMode + "; speed=" + ds.Speed.ToString("0.##") + "x");
            try
            {
                if (session.CurrentItem.Kind == MediaKind.Video)
                {
                    if (session.MediaPlayer != null)
                    {
                        try { session.MediaPlayer.SetRate((float)ds.Speed); }
                        catch (Exception ex) { AppLog.Warn("Could not set video speed on " + session.Display.Label + ": " + ex.Message); }
                    }
                    var videoHost = session.Host as VideoWallpaperHost;
                    if (videoHost != null) videoHost.ApplyLayout(ds.ScaleMode, session.CurrentItem.Width, session.CurrentItem.Height);
                }
                else
                {
                    var imageHost = session.Host as ImageWallpaperHost;
                    if (imageHost != null)
                    {
                        imageHost.SetScaleMode(ds.ScaleMode);
                        imageHost.SetSpeed(ds.Speed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Applying display visual settings failed: " + ex.Message);
            }
        }

        /// <summary>Recomputes the rotation schedule after settings changed and may start a stopped display.</summary>
        public void RefreshRotationSettings(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            if (session == null) return;
            DisplaySettings ds = session.Settings;
            ds.Normalize();
            if (!string.IsNullOrEmpty(ds.PlaylistId) && !PlaylistExists(ds.PlaylistId)) ds.PlaylistId = string.Empty;
            ResetSchedule(session, DateTime.Now);
            bool rotationConfigured = session.Schedule != null && session.Schedule.IsEnabled;
            if (rotationConfigured && session.CurrentItem == null)
            {
                ds.PlaybackStopped = false;
                WallpaperItem first = ChooseNextFromPlaylist(session, null);
                if (first != null)
                {
                    try { StartInternal(session, first, true, true); }
                    catch (Exception ex) { AppLog.Error("Starting rotation playlist failed for " + session.Display.Label, ex); }
                }
                else
                {
                    _settings.Save();
                }
            }
            else
            {
                if (rotationConfigured) ds.PlaybackStopped = false;
                _settings.Save();
            }
            RaiseStateChanged();
        }

        private bool ClearManualPauseBeforeManualAction()
        {
            if (!_manualPaused) return false;
            _manualPaused = false;
            foreach (DisplayPlaybackSession session in _sessions.Values)
            {
                ApplyPauseForSession(session, false);
            }
            return true;
        }

        private DisplayPlaybackSession RequireSession(string displayId)
        {
            DisplayPlaybackSession session = GetSession(displayId);
            if (session == null) throw new InvalidOperationException("所选显示器当前未连接。");
            return session;
        }

        private DisplayPlaybackSession GetSession(string displayId)
        {
            if (string.IsNullOrEmpty(displayId)) return null;
            DisplayPlaybackSession session;
            return _sessions.TryGetValue(displayId, out session) ? session : null;
        }

        private WallpaperItem FindWallpaper(string wallpaperId)
        {
            if (string.IsNullOrEmpty(wallpaperId)) return null;
            return _library.Wallpapers.FirstOrDefault(w =>
                string.Equals(w.Id, wallpaperId, StringComparison.OrdinalIgnoreCase));
        }

        private bool PlaylistExists(string playlistId)
        {
            if (string.IsNullOrEmpty(playlistId)) return false;
            return _library.GetPlaylists().Any(p => string.Equals(p.Id, playlistId, StringComparison.OrdinalIgnoreCase));
        }

        private List<WallpaperItem> GetPlaylistItems(string playlistId)
        {
            if (string.IsNullOrEmpty(playlistId)) return new List<WallpaperItem>();
            try { return _library.GetPlaylistItems(playlistId); }
            catch (Exception ex)
            {
                AppLog.Warn("Could not read playlist " + playlistId + ": " + ex.Message);
                return new List<WallpaperItem>();
            }
        }

        private WallpaperItem ChooseNextFromPlaylist(DisplayPlaybackSession session, string currentId)
        {
            List<WallpaperItem> items = GetPlaylistItems(session.Settings.PlaylistId);
            if (items.Count == 0) return null;
            return PlaylistRotation.ChooseNext(items, currentId, session.Settings.RotationOrder, _random);
        }

        private void ResetSchedule(DisplayPlaybackSession session, DateTime now)
        {
            DisplaySettings ds = session.Settings;
            ds.Normalize();
            if (!string.IsNullOrEmpty(ds.PlaylistId) && !PlaylistExists(ds.PlaylistId)) ds.PlaylistId = string.Empty;
            if (string.IsNullOrEmpty(ds.PlaylistId) || !ds.RotationEnabled)
            {
                session.Schedule = null;
                return;
            }
            List<TimeSpan> dailyTimes;
            string error;
            if (!DailyTimeParser.TryParse(ds.DailyTimes, out dailyTimes, out error))
            {
                AppLog.Warn("Ignoring invalid daily times for " + session.Display.Label + ": " + error);
                dailyTimes = new List<TimeSpan>();
            }
            var schedule = new RotationSchedule(ds.RotationIntervalMinutes, dailyTimes);
            if (!schedule.IsEnabled)
            {
                session.Schedule = null;
                return;
            }
            schedule.Reset(now);
            session.Schedule = schedule;
        }

        private void RestoreDisplaySession(DisplayPlaybackSession session)
        {
            DisplaySettings ds = session.Settings;
            ds.Normalize();
            if (ds.PlaybackStopped) return;
            WallpaperItem item = FindWallpaper(ds.WallpaperId);
            if (item == null && !string.IsNullOrEmpty(ds.WallpaperId))
            {
                ds.WallpaperId = string.Empty;
                _settings.Save();
            }
            if (item == null)
            {
                ResetSchedule(session, DateTime.Now);
                if (session.Schedule != null && session.Schedule.IsEnabled) item = ChooseNextFromPlaylist(session, null);
            }
            if (item == null) return;
            try
            {
                StartInternal(session, item, true, true);
            }
            catch (Exception ex)
            {
                AppLog.Error("Restoring wallpaper failed for " + session.Display.Label, ex);
            }
        }

        private void StartInternal(
            DisplayPlaybackSession session,
            WallpaperItem item,
            bool resetSchedule,
            bool persistWallpaper)
        {
            if (item == null) throw new ArgumentNullException("item");
            string fullPath = _library.GetWallpaperFilePath(item);
            if (!File.Exists(fullPath)) throw new FileNotFoundException("找不到要播放的壁纸文件。", fullPath);

            AppLog.Info("Applying wallpaper '" + item.Title + "' (" + item.Kind + ") to " + session.Display.Label + ": " + fullPath);
            DisposeMediaObjects(session, true);
            session.CurrentItem = item;
            session.CurrentPath = fullPath;
            session.IsAutoPaused = false;
            session.IsPaused = false;
            session.LastReattachAttemptUtc = DateTime.MinValue;
            session.LastProgressLogUtc = DateTime.UtcNow;
            session.LastLoggedState = VLCState.NothingSpecial;

            try
            {
                BuildSessionMedia(session);
            }
            catch (Exception ex)
            {
                AppLog.Error("Starting wallpaper playback failed on " + session.Display.Label, ex);
                session.CurrentItem = null;
                session.CurrentPath = null;
                session.Schedule = null;
                DisposeMediaObjects(session, false);
                session.Settings.WallpaperId = string.Empty;
                _settings.Save();
                RaiseStateChanged();
                throw new InvalidOperationException("无法在“" + session.Display.Label + "”上显示壁纸：" + FriendlyStartError(ex), ex);
            }

            session.Settings.WallpaperId = item.Id;
            session.Settings.PlaybackStopped = false;
            if (resetSchedule) ResetSchedule(session, DateTime.Now);
            if (persistWallpaper) _settings.Save();
            AppLog.Info("Wallpaper playback started on " + session.Display.Label + ": " + item.Title);
            RaiseStateChanged();
        }

        private static string FriendlyStartError(Exception exception)
        {
            if (exception is InvalidOperationException) return exception.Message;
            return exception.Message;
        }

        private void EnsureCoreInitialized()
        {
            if (_coreInitialized) return;
            try
            {
                LibVLCSharp.Shared.Core.Initialize();
                _coreInitialized = true;
                AppLog.Info("LibVLC core initialized.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("LibVLC 初始化失败。请确认程序目录包含 libvlc 运行文件。", ex);
            }
        }

        private static LibVLC CreateLibVlc()
        {
            return new LibVLC(
                "--no-audio",
                "--no-video-title-show",
                "--no-osd",
                "--no-snapshot-preview",
                "--avcodec-hw=any");
        }

        private void BuildSessionMedia(DisplayPlaybackSession session)
        {
            DisplaySettings ds = session.Settings;
            ds.Normalize();
            var bounds = new Rectangle(session.Display.X, session.Display.Y, session.Display.Width, session.Display.Height);
            if (session.CurrentItem.Kind == MediaKind.Video)
            {
                LibVLC libVlc = null;
                Media media = null;
                MediaPlayer player = null;
                VideoWallpaperHost host = null;
                try
                {
                    EnsureCoreInitialized();
                    libVlc = CreateLibVlc();
                    media = new Media(libVlc, session.CurrentPath, FromType.FromPath);
                    media.AddOption(":input-repeat=65535");
                    media.AddOption(":no-audio");
                    player = new MediaPlayer(libVlc)
                    {
                        EnableKeyInput = false,
                        EnableMouseInput = false
                    };
                    player.EndReached += OnEndReached;
                    host = new VideoWallpaperHost();
                    host.Attach(player, bounds, ds.ScaleMode, session.CurrentItem.Width, session.CurrentItem.Height);
                    player.Media = media;
                    player.Play();
                    host.ApplyLayout(ds.ScaleMode, session.CurrentItem.Width, session.CurrentItem.Height);
                    TrySetVideoRate(player, ds.Speed);

                    session.LibVlc = libVlc;
                    session.Media = media;
                    session.MediaPlayer = player;
                    session.Host = host;
                    session.LastLoggedState = player.State;
                    session.LastProgressLogUtc = DateTime.UtcNow;
                    AppLog.Info(string.Format(
                        "Video playback requested on {0}: state={1}; length={2}ms; screen=({3},{4}) {5}x{6}; scale={7}; speed={8}x",
                        session.Display.Label, player.State, player.Length, bounds.X, bounds.Y, bounds.Width, bounds.Height, ds.ScaleMode, ds.Speed.ToString("0.##")));
                }
                catch
                {
                    if (host != null) { try { host.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup video host failed: " + ex.Message); } }
                    if (player != null)
                    {
                        player.EndReached -= OnEndReached;
                        try { player.Stop(); } catch (Exception ex) { AppLog.Warn("Cleanup video player stop failed: " + ex.Message); }
                        try { player.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup video player dispose failed: " + ex.Message); }
                    }
                    if (media != null) { try { media.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup media failed: " + ex.Message); } }
                    if (libVlc != null) { try { libVlc.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup LibVLC failed: " + ex.Message); } }
                    throw;
                }
            }
            else
            {
                var host = new ImageWallpaperHost();
                try
                {
                    host.Attach(session.CurrentPath, session.CurrentItem.Kind, bounds, ds.ScaleMode, ds.Speed);
                    session.Host = host;
                    AppLog.Info(string.Format(
                        "Image playback requested on {0}: kind={1}; screen=({2},{3}) {4}x{5}; scale={6}; speed={7}x",
                        session.Display.Label, session.CurrentItem.Kind, bounds.X, bounds.Y, bounds.Width, bounds.Height, ds.ScaleMode, ds.Speed.ToString("0.##")));
                }
                catch
                {
                    try { host.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup image host failed: " + ex.Message); }
                    throw;
                }
            }
            ApplyPauseForSession(session, true);
        }

        private static void TrySetVideoRate(MediaPlayer player, double speed)
        {
            try { player.SetRate((float)Math.Max(0.25, Math.Min(3.0, speed))); }
            catch (Exception ex) { AppLog.Warn("Setting initial video rate failed: " + ex.Message); }
        }

        private void OnEndReached(object sender, EventArgs e)
        {
            AppLog.Info("LibVLC EndReached event (input-repeat should restart playback).");
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_disposed) return;
            try
            {
                DateTime nowUtc = DateTime.UtcNow;
                foreach (DisplayPlaybackSession session in _sessions.Values.ToList())
                {
                    if (session.CurrentItem == null) continue;
                    CheckDesktopAttachment(session, nowUtc);
                    CheckVideoPlayback(session, nowUtc);
                }

                bool pauseChanged = false;
                if ((DateTime.UtcNow - _lastFullscreenCheckUtc).TotalMilliseconds >= 900)
                {
                    _lastFullscreenCheckUtc = DateTime.UtcNow;
                    pauseChanged = UpdateFullscreenPauses();
                }

                bool rotationTriggered = false;
                DateTime now = DateTime.Now;
                foreach (DisplayPlaybackSession session in _sessions.Values.ToList())
                {
                    if (session.CurrentItem == null || session.Schedule == null || !session.Schedule.IsEnabled) continue;
                    if (string.IsNullOrEmpty(session.Settings.PlaylistId)) continue;
                    bool paused = _manualPaused || session.IsAutoPaused;
                    RotationTrigger trigger = session.Schedule.Tick(now, paused);
                    if (trigger == RotationTrigger.None) continue;
                    rotationTriggered = true;
                    HandleRotation(session, trigger);
                }

                if (pauseChanged || rotationTriggered) RaiseStateChanged();
            }
            catch (Exception ex)
            {
                AppLog.Error("Playback timer tick failed", ex);
            }
        }

        private void CheckDesktopAttachment(DisplayPlaybackSession session, DateTime nowUtc)
        {
            bool attached;
            string reason = "host-not-created";
            try { attached = session.Host != null && session.Host.IsAttachmentValid(out reason); }
            catch (Exception ex)
            {
                attached = false;
                reason = "attachment-check-exception: " + ex.Message;
            }
            if (attached || session.Reattaching) return;
            if ((nowUtc - session.LastReattachAttemptUtc).TotalSeconds < 2.0) return;
            session.LastReattachAttemptUtc = nowUtc;
            AppLog.Warn("Desktop attachment lost on " + session.Display.Label + " (" + reason + "); starting automatic recovery.");
            TryReattach(session);
        }

        private void CheckVideoPlayback(DisplayPlaybackSession session, DateTime nowUtc)
        {
            if (session.CurrentItem == null || session.CurrentItem.Kind != MediaKind.Video || session.MediaPlayer == null) return;
            MediaPlayer player = session.MediaPlayer;
            VLCState state;
            try { state = player.State; }
            catch (Exception ex)
            {
                AppLog.Warn("Could not read playback state on " + session.Display.Label + ": " + ex.Message);
                return;
            }
            if (state != session.LastLoggedState)
            {
                AppLog.Info("Player state changed on " + session.Display.Label + ": " + session.LastLoggedState + " -> " + state);
                session.LastLoggedState = state;
            }
            if (!session.IsPaused && (state == VLCState.Ended || state == VLCState.Stopped || state == VLCState.Error))
            {
                AppLog.Warn("Unexpected player state " + state + " on " + session.Display.Label + "; requesting playback restart.");
                try
                {
                    player.Stop();
                    player.Play();
                    session.LastLoggedState = player.State;
                    session.LastProgressLogUtc = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    AppLog.Error("Playback restart failed on " + session.Display.Label, ex);
                }
                return;
            }
            if ((nowUtc - session.LastProgressLogUtc).TotalSeconds >= 5.0)
            {
                session.LastProgressLogUtc = nowUtc;
                try
                {
                    AppLog.Info(string.Format(
                        "Playback progress on {0}: state={1}; time={2}ms; length={3}ms; paused={4}; host=0x{5:X}",
                        session.Display.Label, state, player.Time, player.Length, session.IsPaused,
                        session.Host != null ? session.Host.HostWindowHandle.ToInt64() : 0L));
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Could not record playback progress: " + ex.Message);
                }
            }
        }

        private bool UpdateFullscreenPauses()
        {
            if (_disposed) return false;
            bool anyActive = _sessions.Values.Any(s => s.CurrentItem != null);
            var newSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (anyActive)
            {
                HashSet<string> detected = _fullscreenDetector.GetDisplaysToPause(_displays, _settings.PauseMode);
                if (detected != null) newSet = new HashSet<string>(detected, StringComparer.OrdinalIgnoreCase);
            }
            bool changed = false;
            foreach (DisplayPlaybackSession session in _sessions.Values)
            {
                bool shouldPause = session.CurrentItem != null && newSet.Contains(session.Display.Id);
                if (shouldPause == session.IsAutoPaused) continue;
                session.IsAutoPaused = shouldPause;
                ApplyPauseForSession(session, false);
                changed = true;
                AppLog.Info((shouldPause ? "Fullscreen app detected; auto-paused " : "Fullscreen app ended; auto-resumed ") + session.Display.Label
                    + " (mode=" + _settings.PauseMode + ").");
            }
            return changed;
        }

        private void ApplyPauseForSession(DisplayPlaybackSession session, bool force)
        {
            bool shouldPause = session.CurrentItem != null && (_manualPaused || session.IsAutoPaused);
            if (!force && session.IsPaused == shouldPause) return;
            session.IsPaused = shouldPause;
            if (session.CurrentItem == null) return;
            try
            {
                if (session.CurrentItem.Kind == MediaKind.Video)
                {
                    if (session.MediaPlayer != null) session.MediaPlayer.SetPause(shouldPause);
                }
                else if (session.CurrentItem.Kind == MediaKind.Gif)
                {
                    var host = session.Host as ImageWallpaperHost;
                    if (host != null) host.SetPaused(shouldPause);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Applying pause on " + session.Display.Label + " failed: " + ex.Message);
            }
        }

        private bool HandleRotation(DisplayPlaybackSession session, RotationTrigger trigger)
        {
            DisplaySettings ds = session.Settings;
            List<WallpaperItem> items = GetPlaylistItems(ds.PlaylistId);
            if (items.Count == 0)
            {
                AppLog.Warn("Rotation due on " + session.Display.Label + " but its playlist is empty.");
                return false;
            }
            WallpaperItem next = PlaylistRotation.ChooseNext(items,
                session.CurrentItem == null ? null : session.CurrentItem.Id, ds.RotationOrder, _random);
            if (next == null) return false;
            if (session.CurrentItem != null && string.Equals(session.CurrentItem.Id, next.Id, StringComparison.OrdinalIgnoreCase))
            {
                AppLog.Info("Rotation due on " + session.Display.Label + " (" + trigger + "); the playlist has no different item.");
                return false;
            }
            AppLog.Info("Rotating " + session.Display.Label + " (" + trigger + "): " + next.Title);
            try
            {
                StartInternal(session, next, false, true);
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("Automatic rotation failed on " + session.Display.Label, ex);
                return false;
            }
        }

        private void TryReattach(DisplayPlaybackSession session)
        {
            if (session.Reattaching || _disposed || session.CurrentItem == null) return;
            session.Reattaching = true;
            try
            {
                RetireSessionMedia(session);
                BuildSessionMedia(session);
                ReattachCount++;
                AppLog.Info("Automatic desktop recovery succeeded on " + session.Display.Label + ". Reattach count: " + ReattachCount);
            }
            catch (Exception ex)
            {
                AppLog.Error("Automatic desktop recovery attempt failed on " + session.Display.Label + "; will retry", ex);
                try { DisposeMediaObjects(session, false); } catch (Exception cleanup) { AppLog.Warn("Recovery cleanup failed: " + cleanup.Message); }
            }
            finally
            {
                session.Reattaching = false;
            }
        }

        private void RetireSessionMedia(DisplayPlaybackSession session)
        {
            if (!session.HasMedia) return;
            _retiredPlaybacks.Add(new RetiredPlayback
            {
                Host = session.Host,
                Player = session.MediaPlayer,
                Media = session.Media,
                LibVlc = session.LibVlc
            });
            session.Host = null;
            session.MediaPlayer = null;
            session.Media = null;
            session.LibVlc = null;
            session.LastLoggedState = VLCState.NothingSpecial;
            session.IsPaused = false;
            AppLog.Warn("Detached playback resources on " + session.Display.Label + " were set aside. Retired playback sets: " + _retiredPlaybacks.Count);
        }

        private void RetireSessionMediaWithoutLog(DisplayPlaybackSession session)
        {
            if (!session.HasMedia) return;
            _retiredPlaybacks.Add(new RetiredPlayback
            {
                Host = session.Host,
                Player = session.MediaPlayer,
                Media = session.Media,
                LibVlc = session.LibVlc
            });
            session.Host = null;
            session.MediaPlayer = null;
            session.Media = null;
            session.LibVlc = null;
        }

        private void RemoveSessionObjects(DisplayPlaybackSession session)
        {
            bool safe = session.Host == null ? !session.HasMedia : session.Host.IsAttachmentValid(out _);
            if (safe) DisposeMediaObjects(session, true);
            else RetireSessionMediaWithoutLog(session);
            session.CurrentItem = null;
            session.CurrentPath = null;
            session.Schedule = null;
            session.IsAutoPaused = false;
            session.IsPaused = false;
        }

        private void RebuildSessionForGeometry(DisplayPlaybackSession session)
        {
            if (session.CurrentItem == null) return;
            WallpaperItem item = session.CurrentItem;
            DisposeMediaObjects(session, true);
            try
            {
                BuildSessionMedia(session);
                AppLog.Info("Reattached wallpaper after display geometry change on " + session.Display.Label);
            }
            catch (Exception ex)
            {
                AppLog.Error("Rebuilding wallpaper after display geometry change failed on " + session.Display.Label, ex);
                session.CurrentItem = null;
                session.Schedule = null;
                DisposeMediaObjects(session, false);
                session.Settings.WallpaperId = string.Empty;
                _settings.Save();
            }
        }

        private void DisposeMediaObjects(DisplayPlaybackSession session, bool restoreWallpaper)
        {
            MediaPlayer player = session.MediaPlayer;
            Media media = session.Media;
            IWallpaperHost host = session.Host;
            LibVLC libVlc = session.LibVlc;
            session.MediaPlayer = null;
            session.Media = null;
            session.Host = null;
            session.LibVlc = null;
            session.IsPaused = false;
            if (player != null)
            {
                player.EndReached -= OnEndReached;
                try { player.Stop(); }
                catch (Exception ex) { AppLog.Warn("Stopping media player failed: " + ex.Message); }
            }
            if (host != null)
            {
                try { host.Dispose(); }
                catch (Exception ex) { AppLog.Warn("Disposing wallpaper host failed: " + ex.Message); }
                if (restoreWallpaper) DesktopAttachment.TryRestoreWindowsWallpaper();
            }
            if (player != null) { try { player.Dispose(); } catch (Exception ex) { AppLog.Warn("Disposing media player failed: " + ex.Message); } }
            if (media != null) { try { media.Dispose(); } catch (Exception ex) { AppLog.Warn("Disposing media failed: " + ex.Message); } }
            if (libVlc != null) { try { libVlc.Dispose(); } catch (Exception ex) { AppLog.Warn("Disposing LibVLC failed: " + ex.Message); } }
            session.LastLoggedState = VLCState.NothingSpecial;
        }

        private void RaiseStateChanged()
        {
            if (_disposed) return;
            EventHandler handler = StateChanged;
            if (handler == null) return;
            try { handler(this, EventArgs.Empty); }
            catch (Exception ex) { AppLog.Error("Playback state handler failed", ex); }
        }

        private void Library_PlaylistsChanged(object sender, EventArgs e)
        {
            if (_disposed) return;
            bool changed = false;
            foreach (DisplayPlaybackSession session in _sessions.Values)
            {
                DisplaySettings ds = session.Settings;
                if (!string.IsNullOrEmpty(ds.PlaylistId) && !PlaylistExists(ds.PlaylistId))
                {
                    ds.PlaylistId = string.Empty;
                    session.Schedule = null;
                    changed = true;
                }
            }
            if (changed)
            {
                _settings.Save();
                AppLog.Info("A deleted playlist was cleared from one or more display assignments.");
                RaiseStateChanged();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
            try { _library.PlaylistsChanged -= Library_PlaylistsChanged; } catch { }
            foreach (DisplayPlaybackSession session in _sessions.Values.ToList())
            {
                try { DisposeMediaObjects(session, true); }
                catch (Exception ex) { AppLog.Warn("Disposing playback for " + session.Display.Label + " failed: " + ex.Message); }
                session.CurrentItem = null;
                session.CurrentPath = null;
                session.Schedule = null;
            }
            _sessions.Clear();
            _retiredPlaybacks.Clear();
            AppLog.Info("Playback service disposed.");
        }

        private sealed class RetiredPlayback
        {
            public IWallpaperHost Host;
            public MediaPlayer Player;
            public Media Media;
            public LibVLC LibVlc;
        }
    }
}
