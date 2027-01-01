using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LiveWall.Core;
using LiveWall.Core.Models;
using LiveWall.Core.Playback;
using LiveWall.Core.Settings;

namespace LiveWall.Stage3Harness
{
    internal static class Program
    {
        private static int _failures;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("===== LiveWall Stage 3 rule harness =====");
            TestDailyTimeParser();
            TestRotationSchedule();
            TestPlaylistRotation();
            TestFullscreenPolicy();
            TestDisplaySettingsPersistence();
            Console.WriteLine(_failures == 0 ? "RESULT: ALL CHECKS PASSED" : "RESULT: " + _failures + " CHECK(S) FAILED");
            return _failures == 0 ? 0 : 1;
        }

        private static void TestDailyTimeParser()
        {
            List<TimeSpan> times;
            string error;
            Check(DailyTimeParser.TryParse("08:00, 20:30，08:00", out times, out error), "daily parser accepts comma and Chinese comma");
            Check(error == null && times.Count == 2 && times[0] == new TimeSpan(8, 0, 0) && times[1] == new TimeSpan(20, 30, 0), "daily parser sorts and deduplicates times");
            Check(DailyTimeParser.TryParse("8:05; 23:59", out times, out error) && times.Count == 2, "daily parser accepts one-digit hour and semicolon");
            Check(DailyTimeParser.TryParse("   ", out times, out error) && times.Count == 0 && error == null, "empty daily time is valid (disabled)");
            Check(!DailyTimeParser.TryParse("25:00", out times, out error) && !string.IsNullOrEmpty(error), "daily parser rejects 25:00");
            Check(!DailyTimeParser.TryParse("08:60", out times, out error), "daily parser rejects 08:60");
            Check(!DailyTimeParser.TryParse("8am", out times, out error), "daily parser rejects non HH:mm text");
            Check(DailyTimeParser.Format(new[] { new TimeSpan(20, 30, 0), new TimeSpan(8, 0, 0) }) == "08:00, 20:30", "daily parser formats sorted HH:mm");
        }

        private static void TestRotationSchedule()
        {
            var start = new DateTime(2027, 1, 1, 10, 0, 0);
            var schedule = new RotationSchedule(15, Enumerable.Empty<TimeSpan>());
            schedule.Reset(start);
            Check(schedule.NextIntervalAt == start.AddMinutes(15), "interval schedule starts from reset time");
            Check(schedule.Tick(start.AddMinutes(14), false) == RotationTrigger.None, "interval not due early");
            Check(schedule.Tick(start.AddMinutes(15), false) == RotationTrigger.Interval, "interval due at N minutes");
            Check(schedule.NextIntervalAt == start.AddMinutes(30), "interval advances after trigger");

            var daily = new RotationSchedule(0, new[] { new TimeSpan(10, 3, 0), new TimeSpan(10, 3, 0) });
            daily.Reset(start);
            Check(daily.DailyTimes.Count == 1, "duplicate daily times are removed");
            Check(daily.NextDailyAt == new DateTime(2027, 1, 1, 10, 3, 0), "daily due is today when still ahead");
            Check(daily.Tick(start.AddMinutes(2), false) == RotationTrigger.None, "daily not due early");
            Check(daily.Tick(start.AddMinutes(3), false) == RotationTrigger.Daily, "daily trigger fires once");
            Check(daily.NextDailyAt == new DateTime(2027, 1, 2, 10, 3, 0), "daily trigger advances to tomorrow");
            Check(daily.Tick(start.AddMinutes(3), false) == RotationTrigger.None, "daily does not fire twice in the same minute");

            var combined = new RotationSchedule(5, new[] { new TimeSpan(10, 3, 0) });
            combined.Reset(start);
            Check(combined.Tick(start.AddMinutes(3), false) == RotationTrigger.Daily, "daily takes precedence when interval is also due");
            Check(combined.NextIntervalAt == start.AddMinutes(8), "daily trigger resets interval timer");
            Check(combined.Tick(start.AddMinutes(5), false) == RotationTrigger.None, "old interval due time no longer triggers after daily reset");
            Check(combined.Tick(start.AddMinutes(8), false) == RotationTrigger.Interval, "interval resumes after reset period");

            var simultaneous = new RotationSchedule(15, new[] { new TimeSpan(10, 15, 0) });
            simultaneous.Reset(start);
            Check(simultaneous.Tick(start.AddMinutes(15), false) == RotationTrigger.Daily, "daily wins when interval and daily are exactly simultaneous");
            Check(simultaneous.NextIntervalAt == start.AddMinutes(30), "simultaneous daily resets interval to now plus interval");

            var paused = new RotationSchedule(5, new[] { new TimeSpan(10, 3, 0) });
            paused.Reset(start);
            Check(paused.Tick(start.AddMinutes(3), true) == RotationTrigger.None, "paused schedule does not fire");
            Check(paused.NextDailyAt == new DateTime(2027, 1, 1, 10, 3, 0), "paused schedule keeps overdue time pending");
            Check(paused.Tick(start.AddMinutes(4), false) == RotationTrigger.Daily, "overdue daily fires once after resume");
            Check(paused.NextDailyAt == new DateTime(2027, 1, 2, 10, 3, 0), "overdue daily advances after firing");

            var passed = new RotationSchedule(0, new[] { new TimeSpan(9, 0, 0) });
            passed.Reset(start);
            Check(passed.NextDailyAt == new DateTime(2027, 1, 2, 9, 0, 0), "daily time already passed schedules tomorrow");

            var disabled = new RotationSchedule(0, Enumerable.Empty<TimeSpan>());
            disabled.Reset(start);
            Check(!disabled.IsEnabled && disabled.NextSwitchAt == null && disabled.Tick(start.AddDays(1), false) == RotationTrigger.None, "disabled schedule never fires");
        }

        private static void TestPlaylistRotation()
        {
            var items = new List<WallpaperItem>
            {
                new WallpaperItem { Id = "a", Title = "A" },
                new WallpaperItem { Id = "b", Title = "B" },
                new WallpaperItem { Id = "c", Title = "C" }
            };
            Check(PlaylistRotation.ChooseNext(items, "a", RotationOrder.Sequential, new Random(1)).Id == "b", "sequential next A -> B");
            Check(PlaylistRotation.ChooseNext(items, "b", RotationOrder.Sequential, new Random(1)).Id == "c", "sequential next B -> C");
            Check(PlaylistRotation.ChooseNext(items, "c", RotationOrder.Sequential, new Random(1)).Id == "a", "sequential wraps C -> A");
            Check(PlaylistRotation.ChooseNext(items, "not-in-list", RotationOrder.Sequential, new Random(1)).Id == "a", "sequential starts at first when current is absent");
            Check(PlaylistRotation.ChooseNext(new[] { items[0] }, "a", RotationOrder.Sequential, new Random(1)).Id == "a", "single-item playlist returns same item");
            Check(PlaylistRotation.ChooseNext(new List<WallpaperItem>(), "a", RotationOrder.Sequential, new Random(1)) == null, "empty playlist returns null");

            var rng = new Random(1234);
            bool randomNeverRepeats = true;
            for (int i = 0; i < 30; i++)
            {
                WallpaperItem next = PlaylistRotation.ChooseNext(items, "b", RotationOrder.Random, rng);
                if (next == null || next.Id == "b") randomNeverRepeats = false;
            }
            Check(randomNeverRepeats, "random next never chooses current item when alternatives exist");
            Check(PlaylistRotation.ChooseNext(items, "a", RotationOrder.Random, new Random(3)) != null, "random next returns an item");
        }

        private static void TestFullscreenPolicy()
        {
            var displays = new[]
            {
                new DisplayDescriptor { Id = "D1", DeviceName = "D1", Label = "主显示器", X = 0, Y = 0, Width = 1920, Height = 1080, IsPrimary = true, IsConnected = true },
                new DisplayDescriptor { Id = "D2", DeviceName = "D2", Label = "显示器 2", X = 1920, Y = 0, Width = 1920, Height = 1080, IsPrimary = false, IsConnected = true }
            };
            var none = FullscreenPolicy.GetDisplaysToPause(displays, Enumerable.Empty<WindowDescriptor>(), FullscreenPauseMode.AffectedDisplay);
            Check(none.Count == 0, "no windows leads to no fullscreen pauses");

            var desktop = new WindowDescriptor { Handle = new IntPtr(1), ClassName = "Progman", X = 0, Y = 0, Width = 3840, Height = 1080, IsVisible = true };
            Check(FullscreenPolicy.GetDisplaysToPause(displays, new[] { desktop }, FullscreenPauseMode.AffectedDisplay).Count == 0, "desktop shell window is ignored");

            var taskbar = new WindowDescriptor { Handle = new IntPtr(2), ClassName = "Shell_TrayWnd", X = 0, Y = 0, Width = 3840, Height = 1080, IsVisible = true };
            Check(FullscreenPolicy.GetDisplaysToPause(displays, new[] { taskbar }, FullscreenPauseMode.AffectedDisplay).Count == 0, "taskbar shell window is ignored");

            var own = new WindowDescriptor { Handle = new IntPtr(3), ClassName = "HwndWrapper[LiveWall]", X = 0, Y = 0, Width = 1920, Height = 1080, IsVisible = true, IsOwnProcess = true };
            Check(FullscreenPolicy.GetDisplaysToPause(displays, new[] { own }, FullscreenPauseMode.AffectedDisplay).Count == 0, "own process window is ignored");

            var cloaked = new WindowDescriptor { Handle = new IntPtr(4), ClassName = "ApplicationFrameWindow", X = 0, Y = 0, Width = 1920, Height = 1080, IsVisible = true, IsCloaked = true };
            Check(FullscreenPolicy.GetDisplaysToPause(displays, new[] { cloaked }, FullscreenPauseMode.AffectedDisplay).Count == 0, "cloaked UWP window is ignored");

            var borderless = new WindowDescriptor { Handle = new IntPtr(5), ClassName = "UnityWndClass", ProcessId = 1234, X = 0, Y = 0, Width = 1920, Height = 1080, IsVisible = true };
            var affected = FullscreenPolicy.GetDisplaysToPause(displays, new[] { borderless }, FullscreenPauseMode.AffectedDisplay);
            Check(affected.Count == 1 && affected.Contains("D1"), "borderless fullscreen pauses only its display by default");
            Check(!affected.Contains("D2"), "unaffected second display keeps playing by default");

            var all = FullscreenPolicy.GetDisplaysToPause(displays, new[] { borderless }, FullscreenPauseMode.AllDisplays);
            Check(all.Count == 2 && all.Contains("D1") && all.Contains("D2"), "pause-all mode pauses every connected display");

            var browserOnSecond = new WindowDescriptor { Handle = new IntPtr(6), ClassName = "Chrome_WidgetWin_1", ProcessId = 4321, X = 1920, Y = 0, Width = 1920, Height = 1080, IsVisible = true };
            var secondAffected = FullscreenPolicy.GetDisplaysToPause(displays, new[] { browserOnSecond }, FullscreenPauseMode.AffectedDisplay);
            Check(secondAffected.Count == 1 && secondAffected.Contains("D2"), "browser fullscreen on display 2 pauses display 2 only");

            var maximized = new WindowDescriptor { Handle = new IntPtr(7), ClassName = "Notepad", X = 0, Y = 0, Width = 1920, Height = 1032, IsVisible = true };
            Check(FullscreenPolicy.GetDisplaysToPause(displays, new[] { maximized }, FullscreenPauseMode.AffectedDisplay).Count == 0, "maximized window leaving taskbar space is not fullscreen");

            var spanning = new WindowDescriptor { Handle = new IntPtr(8), ClassName = "VideoOverlay", X = 0, Y = 0, Width = 3840, Height = 1080, IsVisible = true };
            var spanningAffected = FullscreenPolicy.GetDisplaysToPause(displays, new[] { spanning }, FullscreenPauseMode.AffectedDisplay);
            Check(spanningAffected.Count == 2, "window spanning both displays pauses both affected displays");
        }

        private static void TestDisplaySettingsPersistence()
        {
            string root = Path.Combine(Path.GetTempPath(), "LiveWall-Stage3-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                AppPaths paths = AppPaths.Create(root);
                paths.EnsureCreated();
                var settings = new SettingsService(paths);
                settings.Load();
                Check(settings.PauseMode == FullscreenPauseMode.AffectedDisplay, "default fullscreen pause mode affects only the active display");
                Check(settings.Displays.Count == 0, "new settings have no per-display records");

                DisplaySettings display = settings.GetDisplay(@"\\.\DISPLAY1");
                display.WallpaperId = "wallpaper-a";
                display.PlaylistId = "playlist-a";
                display.ScaleMode = WallpaperScaleMode.Fill;
                display.Speed = 1.75;
                display.RotationIntervalMinutes = 30;
                display.DailyTimes = "08:00, 20:30";
                display.RotationOrder = RotationOrder.Random;
                settings.SetPauseMode(FullscreenPauseMode.AllDisplays);
                settings.SetSelectedDisplay(@"\\.\DISPLAY1");
                settings.Save();

                var reloaded = new SettingsService(paths);
                reloaded.Load();
                DisplaySettings restored = reloaded.FindDisplay(@"\\.\DISPLAY1");
                Check(restored != null, "per-display settings persist after restart");
                Check(restored != null && restored.WallpaperId == "wallpaper-a" && restored.PlaylistId == "playlist-a", "wallpaper and playlist assignment persist");
                Check(restored != null && restored.ScaleMode == WallpaperScaleMode.Fill && Math.Abs(restored.Speed - 1.75) < 0.001, "scale mode and speed persist");
                Check(restored != null && restored.RotationIntervalMinutes == 30 && restored.DailyTimes == "08:00, 20:30" && restored.RotationOrder == RotationOrder.Random, "rotation settings persist");
                Check(reloaded.PauseMode == FullscreenPauseMode.AllDisplays, "fullscreen pause mode persists");
                Check(reloaded.Settings.SelectedDisplayId == @"\\.\DISPLAY1", "selected target display persists");

                DisplaySettings clamped = reloaded.GetDisplay(@"\\.\DISPLAY2");
                clamped.Speed = 99.0;
                clamped.RotationIntervalMinutes = -5;
                reloaded.Save();
                var reloadedClamped = new SettingsService(paths);
                reloadedClamped.Load();
                DisplaySettings clamped2 = reloadedClamped.FindDisplay(@"\\.\DISPLAY2");
                Check(clamped2 != null && Math.Abs(clamped2.Speed - 3.0) < 0.001, "speed is clamped to 3.0 on save");
                Check(clamped2 != null && clamped2.RotationIntervalMinutes == 0, "negative interval is clamped to zero on save");

                Check(reloadedClamped.ClearWallpaperReference("wallpaper-a") == 1 && reloadedClamped.FindDisplay(@"\\.\DISPLAY1").WallpaperId == "", "clearing a deleted wallpaper reference updates display settings");
                Check(reloadedClamped.ClearPlaylistReference("playlist-a") == 1 && reloadedClamped.FindDisplay(@"\\.\DISPLAY1").PlaylistId == "", "clearing a deleted playlist reference updates display settings");

                // Stage 2 settings JSON did not contain display or fullscreen fields. It must still load.
                File.WriteAllText(paths.SettingsPath, "{\"theme\":\"Light\"}", new UTF8Encoding(false));
                var legacy = new SettingsService(paths);
                legacy.Load();
                Check(legacy.Theme == ThemeMode.Light, "Stage 2 theme-only settings remain readable");
                Check(legacy.PauseMode == FullscreenPauseMode.AffectedDisplay && legacy.Displays.Count == 0, "legacy settings get safe Stage 3 defaults");

                // Editors such as Windows Notepad may save UTF-8 with a BOM. Settings must
                // still load instead of silently reverting to defaults.
                File.WriteAllText(paths.SettingsPath, "\uFEFF" + "{\"theme\":\"Light\"}", new UTF8Encoding(false));
                var bomSettings = new SettingsService(paths);
                bomSettings.Load();
                Check(bomSettings.Theme == ThemeMode.Light, "settings with a UTF-8 BOM remain readable");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        private static void Check(bool condition, string name)
        {
            if (condition) Console.WriteLine("PASS  " + name);
            else { Console.WriteLine("FAIL  " + name); _failures++; }
        }
    }
}
