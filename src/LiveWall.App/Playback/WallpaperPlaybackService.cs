using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using LiveWall.App.Desktop;
using LiveWall.Core;
using LiveWall.Core.Models;
using WinForms = System.Windows.Forms;

namespace LiveWall.App.Playback
{
    internal sealed class WallpaperPlaybackService : IDisposable
    {
        private readonly DispatcherTimer _watchdog;
        private readonly List<RetiredSession> _retiredSessions = new List<RetiredSession>();
        private LibVLC _libVlc;
        private MediaPlayer _mediaPlayer;
        private Media _media;
        private IWallpaperHost _host;
        private string _currentPath;
        private bool _isPlaying;
        private bool _disposed;
        private bool _reattaching;
        private bool _coreInitialized;
        private VLCState _lastLoggedState = VLCState.NothingSpecial;
        private DateTime _lastProgressLogUtc = DateTime.MinValue;
        private DateTime _lastReattachAttemptUtc = DateTime.MinValue;

        public WallpaperPlaybackService(Dispatcher dispatcher)
        {
            _watchdog = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(750)
            };
            _watchdog.Tick += Watchdog_Tick;
        }

        public bool IsPlaying { get { return _isPlaying && !_disposed; } }
        public WallpaperItem CurrentItem { get; private set; }
        public WallpaperItem LastItem { get; private set; }
        public int ReattachCount { get; private set; }
        public event EventHandler StateChanged;

        public void Start(WallpaperItem item, string filePath)
        {
            if (_disposed) throw new ObjectDisposedException("WallpaperPlaybackService");
            if (item == null) throw new ArgumentNullException("item");
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("必须提供壁纸文件路径。", "filePath");
            string fullPath = Path.GetFullPath(filePath);
            if (!File.Exists(fullPath)) throw new FileNotFoundException("找不到要播放的壁纸文件。", fullPath);

            if (_isPlaying || _host != null || _mediaPlayer != null || _libVlc != null || CurrentItem != null)
            {
                StopInternal("replacing current wallpaper");
            }

            CurrentItem = item;
            _currentPath = fullPath;
            _isPlaying = true;
            _lastLoggedState = VLCState.NothingSpecial;
            _lastProgressLogUtc = DateTime.UtcNow;
            _lastReattachAttemptUtc = DateTime.MinValue;
            AppLog.Info("Applying wallpaper '" + item.Title + "' (" + item.Kind + "): " + fullPath);

            try
            {
                if (item.Kind == MediaKind.Video)
                {
                    EnsureCoreInitialized();
                    _libVlc = CreateLibVlc();
                    CreateVideoSession();
                }
                else
                {
                    CreateImageSession();
                }
                LastItem = item;
                _watchdog.Start();
                AppLog.Info("Wallpaper playback started: " + item.Title);
                RaiseStateChanged();
            }
            catch (Exception ex)
            {
                AppLog.Error("Starting wallpaper playback failed for '" + fullPath + "'", ex);
                _isPlaying = false;
                _watchdog.Stop();
                CurrentItem = null;
                _currentPath = null;
                DisposeActiveObjects();
                DisposeLibVlc();
                DesktopAttachment.TryRestoreWindowsWallpaper();
                RaiseStateChanged();
                throw new InvalidOperationException(FriendlyStartError(ex), ex);
            }
        }

        public void Stop()
        {
            if (_disposed) return;
            if (!_isPlaying && _host == null && _mediaPlayer == null && _libVlc == null && CurrentItem == null) return;
            StopInternal("requested");
        }

        public void Forget(WallpaperItem item)
        {
            if (item == null) return;
            if (LastItem == item) LastItem = null;
            if (CurrentItem == item) CurrentItem = null;
            RaiseStateChanged();
        }

        public void Dispose()
        {
            if (_disposed) return;
            try { StopInternal("application exit"); }
            catch (Exception ex) { AppLog.Warn("Stopping playback during dispose failed: " + ex.Message); }
            _disposed = true;
            _watchdog.Stop();
            _watchdog.Tick -= Watchdog_Tick;
            // Detached sessions are intentionally left for process teardown: disposing a
            // LibVLC player whose child window died with Explorer can block indefinitely.
            _retiredSessions.Clear();
        }

        private static string FriendlyStartError(Exception exception)
        {
            if (exception is InvalidOperationException) return exception.Message;
            return "无法在桌面后方显示壁纸：" + exception.Message;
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

        private void CreateVideoSession()
        {
            Media media = null;
            MediaPlayer player = null;
            VideoWallpaperHost host = null;
            try
            {
                media = new Media(_libVlc, _currentPath, FromType.FromPath);
                media.AddOption(":input-repeat=65535");
                media.AddOption(":no-audio");

                player = new MediaPlayer(_libVlc)
                {
                    EnableKeyInput = false,
                    EnableMouseInput = false
                };
                player.EndReached += OnEndReached;

                Rectangle bounds = WinForms.Screen.PrimaryScreen.Bounds;
                host = new VideoWallpaperHost();
                host.Attach(player, bounds);
                player.Media = media;
                player.Play();

                _media = media;
                _mediaPlayer = player;
                _host = host;
                _lastLoggedState = player.State;
                _lastProgressLogUtc = DateTime.UtcNow;
                AppLog.Info(string.Format(
                    "Video playback requested: state={0}; length={1}ms; screen=({2},{3}) {4}x{5}",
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
                    try { host.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: video host dispose failed: " + ex.Message); }
                }
                if (player != null)
                {
                    player.EndReached -= OnEndReached;
                    try { player.Stop(); } catch (Exception ex) { AppLog.Warn("Cleanup: video player stop failed: " + ex.Message); }
                    try { player.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: video player dispose failed: " + ex.Message); }
                }
                if (media != null)
                {
                    try { media.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: video media dispose failed: " + ex.Message); }
                }
                throw;
            }
        }

        private void CreateImageSession()
        {
            ImageWallpaperHost host = null;
            try
            {
                Rectangle bounds = WinForms.Screen.PrimaryScreen.Bounds;
                host = new ImageWallpaperHost();
                host.Attach(_currentPath, CurrentItem.Kind, bounds);
                _host = host;
                AppLog.Info("Image playback requested: kind=" + CurrentItem.Kind + "; screen=(" + bounds.X + "," + bounds.Y + ") "
                    + bounds.Width + "x" + bounds.Height);
            }
            catch
            {
                if (host != null)
                {
                    try { host.Dispose(); } catch (Exception ex) { AppLog.Warn("Cleanup: image host dispose failed: " + ex.Message); }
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
            if (!_isPlaying || _disposed || _reattaching) return;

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

            if (CurrentItem == null || CurrentItem.Kind != MediaKind.Video || _mediaPlayer == null) return;
            MediaPlayer player = _mediaPlayer;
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
            if (_reattaching || _disposed || !_isPlaying || CurrentItem == null) return;
            _reattaching = true;
            try
            {
                AppLog.Info("Automatic recovery: retiring detached playback objects before creating fresh ones.");
                RetireActiveSession();
                if (CurrentItem.Kind == MediaKind.Video)
                {
                    EnsureCoreInitialized();
                    _libVlc = CreateLibVlc();
                    CreateVideoSession();
                }
                else
                {
                    CreateImageSession();
                }
                ReattachCount++;
                AppLog.Info("Automatic desktop recovery succeeded. Reattach count: " + ReattachCount);
            }
            catch (Exception ex)
            {
                AppLog.Error("Automatic desktop recovery attempt failed; will retry", ex);
                try { DisposeActiveObjects(); } catch (Exception cleanup) { AppLog.Warn("Recovery cleanup failed: " + cleanup.Message); }
                try { DisposeLibVlc(); } catch (Exception cleanup) { AppLog.Warn("Recovery LibVLC cleanup failed: " + cleanup.Message); }
            }
            finally
            {
                _reattaching = false;
            }
        }

        private void RetireActiveSession()
        {
            if (_mediaPlayer == null && _media == null && _host == null && _libVlc == null) return;
            _retiredSessions.Add(new RetiredSession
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
            AppLog.Warn("Detached playback resources were set aside to avoid blocking cleanup. Retired sessions: " + _retiredSessions.Count);
        }

        private void StopInternal(string reason)
        {
            bool wasActive = _isPlaying || _host != null || _mediaPlayer != null || _libVlc != null || CurrentItem != null;
            _isPlaying = false;
            _watchdog.Stop();
            DisposeActiveObjects();
            DisposeLibVlc();
            CurrentItem = null;
            _currentPath = null;
            AppLog.Info("Playback stopped: " + reason);
            if (wasActive) RaiseStateChanged();
        }

        private void DisposeActiveObjects()
        {
            MediaPlayer player = _mediaPlayer;
            Media media = _media;
            IWallpaperHost host = _host;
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

        private void RaiseStateChanged()
        {
            EventHandler handler = StateChanged;
            if (handler == null) return;
            try { handler(this, EventArgs.Empty); }
            catch (Exception ex) { AppLog.Error("Playback state handler failed", ex); }
        }

        private sealed class RetiredSession
        {
            public IWallpaperHost Host;
            public MediaPlayer Player;
            public Media Media;
            public LibVLC LibVlc;
        }
    }
}
