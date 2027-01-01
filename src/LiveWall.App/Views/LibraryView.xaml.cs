using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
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

        public LibraryView()
        {
            InitializeComponent();
            WallpaperList.ItemsSource = _visibleItems;
            FilterAll.Checked += Filter_Checked;
            FilterVideo.Checked += Filter_Checked;
            FilterImage.Checked += Filter_Checked;
            FilterGif.Checked += Filter_Checked;
            SortRecentOption.Checked += SortOption_Checked;
            SortNameOption.Checked += SortOption_Checked;
            SortPopup.PlacementTarget = SortButton;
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

            bool inUse = Main.Playback.IsPlaying && Main.Playback.CurrentItem != null
                && string.Equals(Main.Playback.CurrentItem.Id, item.Id, StringComparison.OrdinalIgnoreCase);
            ApplyButton.Content = inUse ? "正在使用" : "设为壁纸";
            ApplyButton.IsEnabled = !inUse;
        }

        internal void OnPlaybackStateChanged()
        {
            if (_ready) UpdateInspector();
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
