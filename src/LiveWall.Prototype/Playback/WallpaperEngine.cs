using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using LiveWall.Prototype.Desktop;
using LiveWall.Prototype.Diagnostics;
using WinForms = System.Windows.Forms;

namespace LiveWall.Prototype.Playback
{
    internal sealed class WallpaperEngine : IDisposable
    {
        private readonly DispatcherTimer _watchdog;
        private readonly List<RetiredPlayback> _retiredPlaybacks = new List<RetiredPlayback>();
        private LibVLC _libVlc;
        private MediaPlayer _mediaPlayer;
        private Media _media;
        private DesktopWallpaperHost _host;
        private string _videoPath;
        private bool _isPlaying;
        private bool _disposed;
        private bool _reattaching;
        private bool _coreInitialized;
        private VLCState _lastLoggedState = VLCState.NothingSpecial;
        private DateTime _lastProgressLogUtc = DateTime.MinValue;
        private DateTime _lastReattachAttemptUtc = DateTime.MinValue;

        public bool IsPlaying
        {
            get { return _isPlaying && !_disposed; }
        }

        public int ReattachCount { get; private set; }

        public event EventHandler Reattached;

        public WallpaperEngine()
        {
            _watchdog = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(750) };
            _watchdog.Tick += Watchdog_Tick;
        }

        public void Start(string videoPath)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("WallpaperEngine");
            }

            if (string.IsNullOrWhiteSpace(videoPath))
            {
                throw new ArgumentException("必须提供一个视频文件路径。", "videoPath");
            }

            string fullPath = Path.GetFullPath(videoPath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException("找不到要播放的视频文件。", fullPath);
            }

            if (_isPlaying || _mediaPlayer != null || _host != null || _libVlc != null)
            {
                StopInternal("starting a new video");
            }

            EnsureCoreInitialized();
            _videoPath = fullPath;
            _isPlaying = true;
            _lastLoggedState = VLCState.NothingSpecial;
            _lastProgressLogUtc = DateTime.UtcNow;
            _lastReattachAttemptUtc = DateTime.MinValue;

            try
            {
                _libVlc = CreateLibVlc();
                CreatePlaybackObjects();
                _watchdog.Start();
                AppLog.Info("Wallpaper playback requested: " + fullPath);
            }
            catch
            {
                _isPlaying = false;
                _watchdog.Stop();
                DisposePlaybackObjects();
                DisposeLibVlc();
                DesktopAttachment.TryRestoreWindowsWallpaper();
                throw;
            }
        }

        public void Stop()
        {
            if (_disposed)
            {
                return;
            }

            if (!_isPlaying && _mediaPlayer == null && _host == null && _libVlc == null)
            {
                return;
            }

            StopInternal("requested");
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _watchdog.Stop();
            _watchdog.Tick -= Watchdog_Tick;
            _isPlaying = false;
            DisposePlaybackObjects();
            DisposeLibVlc();
        }

        private void EnsureCoreInitialized()
        {
            if (_coreInitialized)
            {
                return;
            }

            try
            {
                Core.Initialize();
                _coreInitialized = true;
                AppLog.Info("LibVLC core initialized.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "LibVLC 初始化失败。请确认程序目录中包含 libvlc 运行文件。",
                    ex);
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

        private void CreatePlaybackObjects()
        {
            Media media = null;
            MediaPlayer player = null;
            DesktopWallpaperHost host = null;

            try
            {
                media = new Media(_libVlc, _videoPath, FromType.FromPath);
                // Loop the clip at the input layer so VLC repeats it without player intervention.
                media.AddOption(":input-repeat=65535");
                media.AddOption(":no-audio");

                player = new MediaPlayer(_libVlc)
                {
                    EnableKeyInput = false,
                    EnableMouseInput = false
                };
                player.EndReached += OnEndReached;

                System.Drawing.Rectangle bounds = WinForms.Screen.PrimaryScreen.Bounds;
                host = new DesktopWallpaperHost();
                host.Attach(player, bounds);

                player.Media = media;
                player.Play();

                _media = media;
                _mediaPlayer = player;
                _host = host;
                _lastLoggedState = player.State;
                _lastProgressLogUtc = DateTime.UtcNow;

                AppLog.Info(string.Format(
                    "Playback requested: state={0}; length={1}ms; screen=({2},{3}) {4}x{5}",
                    player.State,
                    player.Length,
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height));
            }
            catch
            {
                if (host != null)
                {
                    try { host.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: host dispose failed: " + ex.Message); }
                }

                if (player != null)
                {
                    player.EndReached -= OnEndReached;
                    try { player.Stop(); } catch (Exception ex) { AppLog.Warn("Cleanup: player stop failed: " + ex.Message); }
                    try { player.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: player dispose failed: " + ex.Message); }
                }

                if (media != null)
                {
                    try { media.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: media dispose failed: " + ex.Message); }
                }

                throw;
            }
        }

        private void OnEndReached(object sender, EventArgs e)
        {
            AppLog.Info("LibVLC EndReached event (input-repeat should restart playback).");
        }

        private void Watchdog_Tick(object sender, EventArgs e)
        {
            if (!_isPlaying || _disposed || _reattaching)
            {
                return;
            }

            string reason = "host-not-created";
            bool attached;
            try
            {
                attached = _host != null && _host.IsAttachmentValid(out reason);
            }
            catch (Exception ex)
            {
                attached = false;
                reason = "attachment-check-exception: " + ex.Message;
                AppLog.Error("Desktop attachment validation threw an exception", ex);
            }

            if (!attached)
            {
                DateTime now = DateTime.UtcNow;
                if ((now - _lastReattachAttemptUtc).TotalSeconds >= 2.0)
                {
                    _lastReattachAttemptUtc = now;
                    AppLog.Warn("Desktop attachment lost (" + reason + "); starting automatic recovery.");
                    TryReattach();
                }

                return;
            }

            MediaPlayer player = _mediaPlayer;
            if (player == null)
            {
                return;
            }

            VLCState state;
            try
            {
                state = player.State;
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not read playback state: " + ex.Message);
                return;
            }

            if (state != _lastLoggedState)
            {
                AppLog.Info("Player state changed: " + _lastLoggedState + " -> " + state);
                _lastLoggedState = state;
            }

            if (state == VLCState.Ended || state == VLCState.Stopped || state == VLCState.Error)
            {
                AppLog.Warn("Unexpected player state " + state + "; requesting playback restart.");
                try
                {
                    player.Stop();
                    player.Play();
                    _lastLoggedState = player.State;
                    _lastProgressLogUtc = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    AppLog.Error("Playback restart failed", ex);
                }

                return;
            }

            DateTime nowUtc = DateTime.UtcNow;
            if ((nowUtc - _lastProgressLogUtc).TotalSeconds >= 5.0)
            {
                _lastProgressLogUtc = nowUtc;
                try
                {
                    AppLog.Info(string.Format(
                        "Playback progress: state={0}; time={1}ms; length={2}ms; host=0x{3:X}",
                        state,
                        player.Time,
                        player.Length,
                        _host != null ? _host.HostWindowHandle.ToInt64() : 0L));
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Could not record playback progress: " + ex.Message);
                }
            }
        }

        private void TryReattach()
        {
            if (_reattaching || _disposed || !_isPlaying)
            {
                return;
            }

            _reattaching = true;
            try
            {
                // The old window was destroyed with Explorer's WorkerW. Stopping the old
                // LibVLC player synchronously can block indefinitely in that state, so set
                // the detached objects aside and create a fresh LibVLC player immediately.
                AppLog.Info("Automatic recovery: retiring detached playback objects before creating fresh ones.");
                RetireDetachedPlayback();
                _libVlc = CreateLibVlc();
                CreatePlaybackObjects();
                ReattachCount++;
                AppLog.Info("Automatic desktop recovery succeeded. Reattach count: " + ReattachCount);

                EventHandler handler = Reattached;
                if (handler != null)
                {
                    try
                    {
                        handler(this, EventArgs.Empty);
                    }
                    catch (Exception ex)
                    {
                        AppLog.Error("Reattached event handler failed", ex);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Automatic desktop recovery attempt failed; will retry", ex);
                try { DisposePlaybackObjects(); } catch (Exception cleanupEx) { AppLog.Warn("Recovery cleanup failed: " + cleanupEx.Message); }
                try { DisposeLibVlc(); } catch (Exception cleanupEx) { AppLog.Warn("Recovery LibVLC cleanup failed: " + cleanupEx.Message); }
            }
            finally
            {
                _reattaching = false;
            }
        }

        private void RetireDetachedPlayback()
        {
            if (_mediaPlayer == null && _media == null && _host == null && _libVlc == null)
            {
                return;
            }

            _retiredPlaybacks.Add(new RetiredPlayback
            {
                Host = _host,
                Player = _mediaPlayer,
                Media = _media,
                LibVlc = _libVlc
            });

            _host = null;
            _mediaPlayer = null;
            _media = null;
            _libVlc = null;
            _lastLoggedState = VLCState.NothingSpecial;

            AppLog.Warn("Detached playback resources were set aside to avoid a blocking cleanup. Retired playback sets: " + _retiredPlaybacks.Count);
        }

        private void StopInternal(string reason)
        {
            _isPlaying = false;
            _watchdog.Stop();
            DisposePlaybackObjects();
            DisposeLibVlc();
            AppLog.Info("Playback stopped: " + reason);
        }

        private void DisposePlaybackObjects()
        {
            MediaPlayer player = _mediaPlayer;
            Media media = _media;
            DesktopWallpaperHost host = _host;
            _mediaPlayer = null;
            _media = null;
            _host = null;

            AppLog.Info("DisposePlaybackObjects: begin.");

            if (player != null)
            {
                player.EndReached -= OnEndReached;
                try
                {
                    player.Stop();
                    AppLog.Info("DisposePlaybackObjects: player.Stop completed.");
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Stopping media player failed: " + ex.Message);
                }
            }

            if (host != null)
            {
                try
                {
                    host.Dispose();
                    AppLog.Info("DisposePlaybackObjects: wallpaper host disposed.");
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Disposing wallpaper host failed: " + ex.Message);
                }

                // The icon host and the wallpaper layer belong to Explorer. Once our host
                // window is gone, ask Windows to repaint the user's configured wallpaper.
                DesktopAttachment.TryRestoreWindowsWallpaper();
            }

            if (player != null)
            {
                try
                {
                    player.Dispose();
                    AppLog.Info("DisposePlaybackObjects: media player disposed.");
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Disposing media player failed: " + ex.Message);
                }
            }

            if (media != null)
            {
                try { media.Dispose(); } catch (Exception ex) { AppLog.Warn("Disposing media failed: " + ex.Message); }
            }

            _lastLoggedState = VLCState.NothingSpecial;
            AppLog.Info("DisposePlaybackObjects: complete.");
        }

        private void DisposeLibVlc()
        {
            LibVLC libVlc = _libVlc;
            _libVlc = null;
            if (libVlc != null)
            {
                try { libVlc.Dispose(); } catch (Exception ex) { AppLog.Warn("Disposing LibVLC failed: " + ex.Message); }
            }
        }

        private sealed class RetiredPlayback
        {
            public DesktopWallpaperHost Host;
            public MediaPlayer Player;
            public Media Media;
            public LibVLC LibVlc;
        }
    }
}
