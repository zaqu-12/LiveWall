using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using LiveWall.App.Converters;
using LiveWall.App.Dialogs;
using LiveWall.Core.Models;
using LiveWall.Core.Playback;
using LiveWall.Core.Settings;

namespace LiveWall.App.Views
{
    public partial class DisplaysView : UserControl
    {
        private readonly ObservableCollection<DisplayListItem> _items = new ObservableCollection<DisplayListItem>();
        private DisplayListItem _selectedItem;
        private bool _ready;
        private bool _suppress;
        private bool _suppressSelection;
        private string _pendingPlaylistId = string.Empty;

        public DisplaysView()
        {
            InitializeComponent();
            DisplayList.ItemsSource = _items;
            FitRadio.Checked += Scale_Checked;
            FillRadio.Checked += Scale_Checked;
            StretchRadio.Checked += Scale_Checked;
            OrderSequentialRadio.Checked += Order_Checked;
            OrderRandomRadio.Checked += Order_Checked;
            IntervalCheck.Checked += IntervalCheck_Changed;
            IntervalCheck.Unchecked += IntervalCheck_Changed;
            DailyCheck.Checked += DailyCheck_Changed;
            DailyCheck.Unchecked += DailyCheck_Changed;
            PlaylistPopup.PlacementTarget = PlaylistChooseButton;
            Loaded += DisplaysView_Loaded;
        }

        private MainWindow Main
        {
            get { return (MainWindow)Window.GetWindow(this); }
        }

        private Window OwnerWindow
        {
            get { return Window.GetWindow(this); }
        }

        private void DisplaysView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_ready) return;
            _ready = true;
            RefreshAll();
        }

        internal void RefreshAll()
        {
            if (!_ready) return;
            var displays = Main.Displays;
            _items.Clear();
            foreach (DisplayDescriptor display in displays)
            {
                _items.Add(new DisplayListItem(display, BuildStatus(display)));
            }
            DisplayCountLabel.Text = displays.Count + " 块";
            bool hasDisplays = displays.Count > 0;
            DisplayList.Visibility = hasDisplays ? Visibility.Visible : Visibility.Collapsed;
            DisplayListEmpty.Visibility = hasDisplays ? Visibility.Collapsed : Visibility.Visible;
            DisplayDetailEmpty.Visibility = hasDisplays ? Visibility.Collapsed : Visibility.Visible;
            DisplayDetailScroll.Visibility = hasDisplays ? Visibility.Visible : Visibility.Collapsed;

            DisplayListItem selected = _items.FirstOrDefault(i =>
                string.Equals(i.Display.Id, Main.SelectedDisplayId, StringComparison.OrdinalIgnoreCase)) ?? _items.FirstOrDefault();
            _suppressSelection = true;
            DisplayList.SelectedItem = selected;
            _suppressSelection = false;
            _selectedItem = selected;
            if (selected != null) LoadSelectedDisplay();
        }

        internal void SyncSelectedDisplayFromMain()
        {
            if (!_ready) return;
            DisplayListItem target = _items.FirstOrDefault(i =>
                string.Equals(i.Display.Id, Main.SelectedDisplayId, StringComparison.OrdinalIgnoreCase));
            if (target == null)
            {
                RefreshAll();
                return;
            }
            _suppressSelection = true;
            DisplayList.SelectedItem = target;
            _suppressSelection = false;
            _selectedItem = target;
            LoadSelectedDisplay();
        }

        internal void OnPlaybackStateChanged()
        {
            if (!_ready) return;
            foreach (DisplayListItem item in _items) item.StatusText = BuildStatus(item.Display);
            UpdateLiveState();
        }

        private string BuildStatus(DisplayDescriptor display)
        {
            WallpaperItem current = Main.Playback.GetCurrentItem(display.Id);
            if (current != null)
            {
                return (Main.Playback.IsPaused(display.Id) ? "已暂停 · " : "正在播放 · ") + current.Title;
            }
            DisplaySettings settings = Main.Settings.FindDisplay(display.Id);
            return settings != null && settings.PlaybackStopped ? "已停止" : "未设置壁纸";
        }

        private void DisplayList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || _suppressSelection) return;
            var item = DisplayList.SelectedItem as DisplayListItem;
            if (item == null) return;
            _selectedItem = item;
            Main.SelectDisplay(item.Display.Id);
        }

        private void LoadSelectedDisplay()
        {
            if (!_ready || _selectedItem == null) return;
            DisplayDescriptor display = _selectedItem.Display;
            DisplaySettings ds = Main.Settings.GetDisplay(display.Id);
            ds.Normalize();
            DisplayDetailTitle.Text = display.Label;
            DisplayDetailMeta.Text = display.Width + " × " + display.Height + " · "
                + (display.IsPrimary ? "主显示器" : "扩展显示器") + " · " + display.DeviceName;

            _suppress = true;
            FitRadio.IsChecked = ds.ScaleMode == WallpaperScaleMode.Fit;
            FillRadio.IsChecked = ds.ScaleMode == WallpaperScaleMode.Fill;
            StretchRadio.IsChecked = ds.ScaleMode == WallpaperScaleMode.Stretch;
            SpeedSlider.Value = ds.Speed;
            SpeedValueText.Text = ds.Speed.ToString("0.00", CultureInfo.InvariantCulture) + "×";
            _pendingPlaylistId = ds.PlaylistId ?? string.Empty;
            UpdatePlaylistLabel();
            OrderSequentialRadio.IsChecked = ds.RotationOrder == RotationOrder.Sequential;
            OrderRandomRadio.IsChecked = ds.RotationOrder == RotationOrder.Random;
            IntervalCheck.IsChecked = ds.RotationIntervalMinutes > 0;
            IntervalTextBox.IsEnabled = IntervalCheck.IsChecked == true;
            IntervalTextBox.Text = ds.RotationIntervalMinutes > 0
                ? ds.RotationIntervalMinutes.ToString(CultureInfo.InvariantCulture)
                : "30";
            bool dailyEnabled = !string.IsNullOrWhiteSpace(ds.DailyTimes);
            DailyCheck.IsChecked = dailyEnabled;
            DailyTimesTextBox.IsEnabled = dailyEnabled;
            DailyTimesTextBox.Text = ds.DailyTimes ?? string.Empty;
            _suppress = false;
            UpdateLiveState();
        }

        private void UpdateLiveState()
        {
            if (!_ready || _selectedItem == null) return;
            DisplayDescriptor display = _selectedItem.Display;
            WallpaperItem current = Main.Playback.GetCurrentItem(display.Id);
            DisplaySettings ds = Main.Settings.FindDisplay(display.Id);
            if (current != null)
            {
                CurrentThumb.Source = ImagePathConverter.Load(current.ThumbnailPath);
                CurrentTitle.Text = current.Title;
                string meta = current.KindLabel;
                if (!string.IsNullOrEmpty(current.DurationText)) meta += " · " + current.DurationText;
                meta += " · " + current.ResolutionText;
                CurrentMeta.Text = meta;
                if (Main.Playback.IsPaused(display.Id))
                {
                    PlaybackStateText.Text = Main.Playback.IsManuallyPaused
                        ? "已暂停（手动暂停）"
                        : "已暂停（检测到全屏应用）";
                }
                else PlaybackStateText.Text = "正在播放";
            }
            else
            {
                CurrentThumb.Source = null;
                CurrentTitle.Text = "尚未设置壁纸";
                CurrentMeta.Text = "从壁纸库选择一张壁纸，或为这个显示器指定播放列表。";
                PlaybackStateText.Text = ds != null && ds.PlaybackStopped ? "已停止" : "未设置壁纸";
            }

            StopDisplayButton.IsEnabled = current != null;
            NextButton.IsEnabled = Main.Playback.HasPlaylistFor(display.Id);
            bool isImage = current != null && current.Kind == MediaKind.Image;
            SpeedSlider.IsEnabled = !isImage;
            SpeedHint.Text = isImage
                ? "图片不受播放速度影响；切换为视频或 GIF 后会启用速度控制。"
                : "GIF 调速按帧延迟换算；视频调速由 LibVLC 实现；图片不受速度影响。";

            DateTime? next = Main.Playback.GetNextSwitchAt(display.Id);
            if (next.HasValue)
            {
                RotationStatusText.Text = "下次切换：" + next.Value.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture)
                    + (current != null && Main.Playback.IsPaused(display.Id) ? "（暂停中）" : "");
            }
            else
            {
                RotationStatusText.Text = "未启用自动轮换";
            }
        }

        private void Scale_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready || _suppress || _selectedItem == null) return;
            DisplaySettings ds = Main.Settings.GetDisplay(_selectedItem.Display.Id);
            if (ReferenceEquals(sender, FitRadio)) ds.ScaleMode = WallpaperScaleMode.Fit;
            else if (ReferenceEquals(sender, StretchRadio)) ds.ScaleMode = WallpaperScaleMode.Stretch;
            else ds.ScaleMode = WallpaperScaleMode.Fill;
            Main.Settings.Save();
            Main.Playback.ApplyVisualSettings(_selectedItem.Display.Id);
        }

        private void Order_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready || _suppress) return;
            // Order is saved with the rotation form; no live action until "保存轮换设置".
        }

        private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready || _suppress || _selectedItem == null) return;
            DisplaySettings ds = Main.Settings.GetDisplay(_selectedItem.Display.Id);
            ds.Speed = Math.Round(SpeedSlider.Value, 2);
            SpeedValueText.Text = ds.Speed.ToString("0.00", CultureInfo.InvariantCulture) + "×";
            Main.Settings.Save();
            Main.Playback.ApplyVisualSettings(_selectedItem.Display.Id);
        }

        private void IntervalCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready || _suppress) return;
            IntervalTextBox.IsEnabled = IntervalCheck.IsChecked == true;
            if (IntervalCheck.IsChecked == true && string.IsNullOrWhiteSpace(IntervalTextBox.Text)) IntervalTextBox.Text = "30";
        }

        private void DailyCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready || _suppress) return;
            DailyTimesTextBox.IsEnabled = DailyCheck.IsChecked == true;
            if (DailyCheck.IsChecked == true && string.IsNullOrWhiteSpace(DailyTimesTextBox.Text))
            {
                DailyTimesTextBox.Text = "08:00";
            }
        }

        private void PlaylistChooseButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem == null) return;
            BuildPlaylistOptions();
            PlaylistPopup.IsOpen = !PlaylistPopup.IsOpen;
        }

        private void BuildPlaylistOptions()
        {
            PlaylistStack.Children.Clear();
            AddPlaylistOption(string.Empty, "不使用播放列表");
            var playlists = Main.Library.GetPlaylists();
            int index = 0;
            foreach (Playlist playlist in playlists)
            {
                index++;
                AddPlaylistOption(playlist.Id, playlist.Name + "  ·  " + playlist.ItemCount + " 项", index);
            }
            if (playlists.Count == 0)
            {
                PlaylistStack.Children.Add(new TextBlock
                {
                    Text = "还没有播放列表。请先到“播放列表”页面创建并添加壁纸。",
                    Margin = new Thickness(9, 5, 9, 8),
                    FontSize = 11.5,
                    Foreground = FindResource("Text3Brush") as Brush,
                    TextWrapping = TextWrapping.Wrap
                });
            }
        }

        private void AddPlaylistOption(string id, string label, int index = 0)
        {
            var option = new RadioButton
            {
                Content = label,
                Tag = id,
                GroupName = "DisplayPlaylistOptionGroup",
                Style = FindResource("FilterRadioButton") as Style,
                Height = 34,
                Margin = new Thickness(0, 0, 0, 3),
                IsChecked = string.Equals(id ?? string.Empty, _pendingPlaylistId ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            };
            AutomationProperties.SetAutomationId(option, index == 0 ? "DisplayPlaylistOptionNone" : "DisplayPlaylistOption_" + index);
            AutomationProperties.SetName(option, label);
            option.Checked += PlaylistOption_Checked;
            PlaylistStack.Children.Add(option);
        }

        private void PlaylistOption_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var option = sender as RadioButton;
            _pendingPlaylistId = option == null ? string.Empty : (option.Tag as string ?? string.Empty);
            UpdatePlaylistLabel();
            PlaylistPopup.IsOpen = false;
        }

        private void UpdatePlaylistLabel()
        {
            string label = "不使用播放列表";
            if (!string.IsNullOrEmpty(_pendingPlaylistId))
            {
                Playlist playlist = Main.Library.GetPlaylists().FirstOrDefault(p =>
                    string.Equals(p.Id, _pendingPlaylistId, StringComparison.OrdinalIgnoreCase));
                if (playlist != null) label = playlist.Name;
                else _pendingPlaylistId = string.Empty;
            }
            PlaylistLabel.Text = label;
        }

        private void SaveRotationButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem == null) return;
            string displayId = _selectedItem.Display.Id;
            DisplaySettings ds = Main.Settings.GetDisplay(displayId);

            int interval = 0;
            if (IntervalCheck.IsChecked == true)
            {
                if (!int.TryParse((IntervalTextBox.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out interval)
                    || interval < 1 || interval > 1440)
                {
                    MessageDialog.ShowError(OwnerWindow, "间隔时间无效", "间隔必须是 1 到 1440 分钟之间的整数。");
                    IntervalTextBox.Focus();
                    return;
                }
            }

            string daily = string.Empty;
            if (DailyCheck.IsChecked == true)
            {
                List<TimeSpan> times;
                string error;
                if (!DailyTimeParser.TryParse(DailyTimesTextBox.Text, out times, out error))
                {
                    MessageDialog.ShowError(OwnerWindow, "每日时刻无效", error);
                    DailyTimesTextBox.Focus();
                    return;
                }
                if (times.Count == 0)
                {
                    MessageDialog.ShowError(OwnerWindow, "每日时刻不能为空", "启用每日固定时刻时，至少填写一个 HH:mm 格式的时刻。");
                    DailyTimesTextBox.Focus();
                    return;
                }
                daily = DailyTimeParser.Format(times);
            }

            if (!string.IsNullOrEmpty(_pendingPlaylistId) && !Main.Library.GetPlaylists().Any(p =>
                string.Equals(p.Id, _pendingPlaylistId, StringComparison.OrdinalIgnoreCase)))
            {
                _pendingPlaylistId = string.Empty;
                UpdatePlaylistLabel();
            }
            bool rotationEnabled = interval > 0 || !string.IsNullOrEmpty(daily);
            if (rotationEnabled && string.IsNullOrEmpty(_pendingPlaylistId))
            {
                MessageDialog.ShowError(OwnerWindow, "还没有选择播放列表", "启用自动轮换前，请先为这个显示器选择播放列表。");
                return;
            }

            ds.PlaylistId = _pendingPlaylistId;
            ds.RotationIntervalMinutes = interval;
            ds.DailyTimes = daily;
            ds.RotationOrder = OrderRandomRadio.IsChecked == true ? RotationOrder.Random : RotationOrder.Sequential;
            if (rotationEnabled) ds.PlaybackStopped = false;
            Main.Settings.Save();
            Main.Playback.RefreshRotationSettings(displayId);
            LoadSelectedDisplay();
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem != null) Main.AdvanceDisplay(_selectedItem.Display.Id);
        }

        private void ChooseWallpaperButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem != null) Main.OpenLibraryForDisplay(_selectedItem.Display.Id);
        }

        private void StopDisplayButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem != null) Main.StopDisplay(_selectedItem.Display.Id);
        }
    }
}
