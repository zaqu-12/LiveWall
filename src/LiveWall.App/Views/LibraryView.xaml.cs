using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using LiveWall.App.Converters;
using LiveWall.Core.Models;

namespace LiveWall.App.Views
{
    public partial class LibraryView : UserControl
    {
        private readonly ObservableCollection<WallpaperItem> _visibleItems = new ObservableCollection<WallpaperItem>();
        private WallpaperItem _selectedItem;
        private bool _ready;
        private bool _subscribed;
        private bool _suppressRefresh;
        private bool _sortByName;
        private bool _syncingDisplayTarget;

        public LibraryView()
        {
            InitializeComponent();
            WallpaperList.ItemsSource = _visibleItems;
            FilterAll.Checked += Filter_Checked;
            FilterVideo.Checked += Filter_Checked;
            FilterImage.Checked += Filter_Checked;
            FilterGif.Checked += Filter_Checked;
            FilterOfficial.Checked += Filter_Checked;
            SortRecentOption.Checked += SortOption_Checked;
            SortNameOption.Checked += SortOption_Checked;
            SortPopup.PlacementTarget = SortButton;
            DisplayTargetPopup.PlacementTarget = DisplayTargetButton;
            Loaded += LibraryView_Loaded;
        }

        private MainWindow Main
        {
            get { return (MainWindow)Window.GetWindow(this); }
        }

        private void LibraryView_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_ready)
            {
                _ready = true;
                if (!_subscribed)
                {
                    Main.Library.LibraryChanged += Library_Changed;
                    _subscribed = true;
                }
                RefreshFromLibrary();
                RefreshDisplayTargets();
            }
        }

        private void Library_Changed(object sender, EventArgs e)
        {
            if (_ready) RefreshFromLibrary();
        }

        internal void RefreshFromLibrary()
        {
            if (!_ready) return;
            string desiredId = _selectedItem == null ? null : _selectedItem.Id;
            string term = (SearchBox.Text ?? string.Empty).Trim();
            MediaKind? kind = null;
            if (FilterVideo.IsChecked == true) kind = MediaKind.Video;
            else if (FilterImage.IsChecked == true) kind = MediaKind.Image;
            else if (FilterGif.IsChecked == true) kind = MediaKind.Gif;

            var query = Main.Library.Wallpapers.AsEnumerable();
            if (term.Length > 0)
            {
                query = query.Where(item =>
                    Contains(item.Title, term)
                    || Contains(item.OriginalFileName, term)
                    || Contains(item.Source, term));
            }
            if (kind.HasValue) query = query.Where(item => item.Kind == kind.Value);
            if (FilterOfficial.IsChecked == true) query = query.Where(item => item.IsOfficial);
            var ordered = _sortByName
                ? query.OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase).ThenByDescending(item => item.ImportedAt)
                : query.OrderByDescending(item => item.ImportedAt).ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase);
            var visible = ordered.ToList();

            _visibleItems.Clear();
            foreach (WallpaperItem item in visible) _visibleItems.Add(item);
            UpdateFilterCounts();

            bool libraryEmpty = Main.Library.Wallpapers.Count == 0;
            bool anyVisible = visible.Count > 0;
            WallpaperList.Visibility = anyVisible ? Visibility.Visible : Visibility.Collapsed;
            EmptyAllPanel.Visibility = libraryEmpty ? Visibility.Visible : Visibility.Collapsed;
            EmptyFilterPanel.Visibility = !libraryEmpty && !anyVisible ? Visibility.Visible : Visibility.Collapsed;

            WallpaperItem selection = null;
            if (desiredId != null)
            {
                selection = visible.FirstOrDefault(item => string.Equals(item.Id, desiredId, StringComparison.OrdinalIgnoreCase));
            }
            if (selection == null && visible.Count > 0) selection = visible[0];
            WallpaperList.SelectedItem = selection;
            SetSelectedItem(selection);
        }

        private void UpdateFilterCounts()
        {
            int all = Main.Library.Wallpapers.Count;
            FilterAll.Content = "全部  " + all;
            FilterVideo.Content = "视频  " + Main.Library.Wallpapers.Count(i => i.Kind == MediaKind.Video);
            FilterImage.Content = "图片  " + Main.Library.Wallpapers.Count(i => i.Kind == MediaKind.Image);
            FilterGif.Content = "GIF  " + Main.Library.Wallpapers.Count(i => i.Kind == MediaKind.Gif);
            FilterOfficial.Content = "官方  " + Main.Library.Wallpapers.Count(i => i.IsOfficial);
        }

        private static bool Contains(string value, string term)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void Filter_Checked(object sender, RoutedEventArgs e)
        {
            if (_ready && !_suppressRefresh) RefreshFromLibrary();
        }

        private void SortOption_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _sortByName = ReferenceEquals(sender, SortNameOption);
            SortLabel.Text = _sortByName ? "名称" : "最近导入";
            SortPopup.IsOpen = false;
            RefreshFromLibrary();
        }

        private void SortButton_Click(object sender, RoutedEventArgs e)
        {
            SortPopup.IsOpen = !SortPopup.IsOpen;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (SearchPlaceholder != null)
            {
                SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_ready && !_suppressRefresh) RefreshFromLibrary();
        }

        private void WallpaperList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            SetSelectedItem(WallpaperList.SelectedItem as WallpaperItem);
        }

        private void SetSelectedItem(WallpaperItem item)
        {
            if (_selectedItem != null) _selectedItem.IsSelected = false;
            _selectedItem = item;
            if (_selectedItem != null) _selectedItem.IsSelected = true;
            UpdateInspector();
        }

        private void UpdateInspector()
        {
            if (!_ready) return;
            if (_selectedItem == null)
            {
                InspectorEmpty.Visibility = Visibility.Visible;
                InspectorContent.Visibility = Visibility.Collapsed;
                return;
            }
            InspectorEmpty.Visibility = Visibility.Collapsed;
            InspectorContent.Visibility = Visibility.Visible;
            WallpaperItem item = _selectedItem;
            InspectorImage.Source = ImagePathConverter.Load(item.ThumbnailPath);
            InspectorBadge.Text = item.BadgeText;
            InspectorTitle.Text = item.Title;
            InspectorFile.Text = item.OriginalFileName;
            InspectorKind.Text = item.KindLabel;
            InspectorResolution.Text = item.ResolutionText;
            InspectorSize.Text = item.SizeText;
            InspectorDuration.Text = item.DurationText;
            InspectorFrameRate.Text = item.FrameRateText;
            InspectorFormat.Text = item.FormatText;
            InspectorImportedAt.Text = item.ImportedAtText;
            InspectorSource.Text = item.Source;
            DurationRow.Visibility = item.DurationMs > 0 ? Visibility.Visible : Visibility.Collapsed;
            FrameRateRow.Visibility = !string.IsNullOrEmpty(item.FrameRateText) ? Visibility.Visible : Visibility.Collapsed;

            UpdateDisplayTargetLabel();
            string targetId = Main.SelectedDisplayId;
            WallpaperItem currentOnTarget = string.IsNullOrEmpty(targetId) ? null : Main.Playback.GetCurrentItem(targetId);
            bool inUse = currentOnTarget != null
                && string.Equals(currentOnTarget.Id, item.Id, StringComparison.OrdinalIgnoreCase);
            ApplyButton.Content = inUse ? "正在使用" : "设为壁纸";
            ApplyButton.IsEnabled = !inUse && !string.IsNullOrEmpty(targetId);
        }

        internal void OnPlaybackStateChanged()
        {
            if (_ready) UpdateInspector();
        }

        internal void OnDisplayContextChanged()
        {
            if (!_ready) return;
            RefreshDisplayTargets();
            UpdateInspector();
        }

        private void RefreshDisplayTargets()
        {
            if (!_ready) return;
            _syncingDisplayTarget = true;
            DisplayTargetStack.Children.Clear();
            var displays = Main.Displays;
            int index = 0;
            foreach (DisplayDescriptor display in displays)
            {
                index++;
                var option = new RadioButton
                {
                    Content = display.Label,
                    Tag = display.Id,
                    GroupName = "ApplyDisplayTargetGroup",
                    Style = FindResource("FilterRadioButton") as Style,
                    Height = 34,
                    Margin = new Thickness(0, 0, 0, 3),
                    IsChecked = string.Equals(display.Id, Main.SelectedDisplayId, StringComparison.OrdinalIgnoreCase)
                };
                AutomationProperties.SetAutomationId(option, "DisplayTargetOption_" + index);
                AutomationProperties.SetName(option, display.Label);
                option.Checked += DisplayTarget_Checked;
                DisplayTargetStack.Children.Add(option);
            }
            if (displays.Count == 0)
            {
                DisplayTargetStack.Children.Add(new TextBlock
                {
                    Text = "没有检测到显示器",
                    Margin = new Thickness(8, 6, 8, 6),
                    FontSize = 12,
                    Foreground = FindResource("Text3Brush") as Brush
                });
            }
            _syncingDisplayTarget = false;
            UpdateDisplayTargetLabel();
        }

        private void UpdateDisplayTargetLabel()
        {
            if (!_ready) return;
            DisplayDescriptor selected = Main.Displays.FirstOrDefault(d =>
                string.Equals(d.Id, Main.SelectedDisplayId, StringComparison.OrdinalIgnoreCase));
            DisplayTargetLabel.Text = selected == null ? "未检测到显示器" : selected.Label;
            DisplayTargetButton.IsEnabled = selected != null;
        }

        private void DisplayTargetButton_Click(object sender, RoutedEventArgs e)
        {
            if (Main.Displays.Count == 0) return;
            DisplayTargetPopup.IsOpen = !DisplayTargetPopup.IsOpen;
        }

        private void DisplayTarget_Checked(object sender, RoutedEventArgs e)
        {
            if (_syncingDisplayTarget) return;
            var option = sender as RadioButton;
            string id = option == null ? null : option.Tag as string;
            if (string.IsNullOrEmpty(id)) return;
            DisplayTargetPopup.IsOpen = false;
            Main.SelectDisplay(id);
            UpdateInspector();
        }

        internal void FocusSearch()
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }

        internal void SelectWallpaperById(string id)
        {
            if (!_ready || string.IsNullOrEmpty(id)) return;
            WallpaperItem found = _visibleItems.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
            if (found == null)
            {
                ResetFilters();
                RefreshFromLibrary();
                found = _visibleItems.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
            }
            if (found == null) return;
            WallpaperList.SelectedItem = found;
            SetSelectedItem(found);
            WallpaperList.ScrollIntoView(found);
        }

        private void ResetFilters()
        {
            _suppressRefresh = true;
            SearchBox.Text = string.Empty;
            FilterAll.IsChecked = true;
            _suppressRefresh = false;
            if (SearchPlaceholder != null) SearchPlaceholder.Visibility = Visibility.Visible;
        }

        private void ClearFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            ResetFilters();
            RefreshFromLibrary();
            SearchBox.Focus();
        }

        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            Main.ImportFromDialog();
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem != null) Main.ApplyWallpaper(_selectedItem);
        }

        private void AddToPlaylistButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem != null) Main.OpenAddToPlaylist(_selectedItem);
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedItem != null) Main.ConfirmDeleteWallpaper(_selectedItem);
        }
    }
}
