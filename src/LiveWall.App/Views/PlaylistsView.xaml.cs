using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LiveWall.App.Dialogs;
using LiveWall.Core.Models;

namespace LiveWall.App.Views
{
    public partial class PlaylistsView : UserControl
    {
        private readonly ObservableCollection<Playlist> _playlists = new ObservableCollection<Playlist>();
        private readonly ObservableCollection<PlaylistRowItem> _rows = new ObservableCollection<PlaylistRowItem>();
        private Playlist _selectedPlaylist;
        private string _selectedPlaylistId;
        private bool _ready;
        private bool _subscribed;

        public PlaylistsView()
        {
            InitializeComponent();
            PlaylistList.ItemsSource = _playlists;
            PlaylistItemsList.ItemsSource = _rows;
            Loaded += PlaylistsView_Loaded;
        }

        private MainWindow Main
        {
            get { return (MainWindow)Window.GetWindow(this); }
        }

        private Window OwnerWindow
        {
            get { return Window.GetWindow(this); }
        }

        private void PlaylistsView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_ready) return;
            _ready = true;
            if (!_subscribed)
            {
                Main.Library.PlaylistsChanged += Library_PlaylistsChanged;
                _subscribed = true;
            }
            RefreshAll();
        }

        private void Library_PlaylistsChanged(object sender, EventArgs e)
        {
            if (_ready) RefreshAll();
        }

        internal void RefreshAll()
        {
            if (!_ready) return;
            string desiredId = _selectedPlaylistId;
            var playlists = Main.Library.GetPlaylists();
            _playlists.Clear();
            foreach (Playlist playlist in playlists) _playlists.Add(playlist);

            PlaylistCountLabel.Text = playlists.Count + " 个列表";
            bool hasPlaylists = playlists.Count > 0;
            PlaylistList.Visibility = hasPlaylists ? Visibility.Visible : Visibility.Collapsed;
            PlaylistListEmpty.Visibility = hasPlaylists ? Visibility.Collapsed : Visibility.Visible;

            Playlist selected = null;
            if (!string.IsNullOrEmpty(desiredId))
            {
                selected = playlists.FirstOrDefault(p => string.Equals(p.Id, desiredId, StringComparison.OrdinalIgnoreCase));
            }
            if (selected == null && hasPlaylists) selected = playlists[0];
            PlaylistList.SelectedItem = selected;
            SelectPlaylist(selected);
        }

        internal void OnPlaybackStateChanged()
        {
            if (!_ready) return;
            foreach (PlaylistRowItem row in _rows)
            {
                row.IsPlaying = IsWallpaperPlaying(row.Item.Id);
            }
        }

        private void PlaylistList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            SelectPlaylist(PlaylistList.SelectedItem as Playlist);
        }

        private void SelectPlaylist(Playlist playlist)
        {
            _selectedPlaylist = playlist;
            _selectedPlaylistId = playlist == null ? null : playlist.Id;
            if (playlist == null)
            {
                PlaylistDetailEmpty.Visibility = Visibility.Visible;
                PlaylistDetailContent.Visibility = Visibility.Collapsed;
                _rows.Clear();
                return;
            }

            PlaylistDetailEmpty.Visibility = Visibility.Collapsed;
            PlaylistDetailContent.Visibility = Visibility.Visible;
            PlaylistDetailTitle.Text = playlist.Name;
            PlaylistDetailMeta.Text = playlist.ItemCount + " 张壁纸 · 更新于 " + playlist.UpdatedAt.ToString("yyyy-MM-dd");
            LoadRows(playlist);
        }

        private void LoadRows(Playlist playlist)
        {
            _rows.Clear();
            var items = Main.Library.GetPlaylistItems(playlist.Id);
            int index = 1;
            foreach (WallpaperItem item in items)
            {
                var row = new PlaylistRowItem(index++, item)
                {
                    IsPlaying = IsWallpaperPlaying(item.Id)
                };
                _rows.Add(row);
            }
            bool hasItems = _rows.Count > 0;
            PlaylistItemsScroll.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
            PlaylistEmptyItems.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
        }

        private bool IsWallpaperPlaying(string wallpaperId)
        {
            foreach (string displayId in Main.Playback.ActiveDisplayIds)
            {
                WallpaperItem current = Main.Playback.GetCurrentItem(displayId);
                if (current != null && string.Equals(current.Id, wallpaperId, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private Func<string, string> NameValidator(string excludingPlaylistId)
        {
            return value =>
            {
                bool duplicate = Main.Library.GetPlaylists().Any(p =>
                    !string.Equals(p.Id, excludingPlaylistId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(p.Name, value, StringComparison.OrdinalIgnoreCase));
                return duplicate ? "已存在同名播放列表。" : null;
            };
        }

        private void NewPlaylistButton_Click(object sender, RoutedEventArgs e)
        {
            string name = TextPromptDialog.Show(
                OwnerWindow,
                "新建播放列表",
                "新建播放列表",
                "给列表起一个便于识别的名称。",
                string.Empty,
                "创建",
                NameValidator(null));
            if (name == null) return;
            try
            {
                string id = Main.Library.CreatePlaylist(name);
                _selectedPlaylistId = id;
                RefreshAll();
            }
            catch (Exception ex)
            {
                MessageDialog.ShowError(OwnerWindow, "无法创建播放列表", ex.Message);
            }
        }

        private void RenamePlaylistButton_Click(object sender, RoutedEventArgs e)
        {
            Playlist playlist = _selectedPlaylist;
            if (playlist == null) return;
            string name = TextPromptDialog.Show(
                OwnerWindow,
                "重命名播放列表",
                "重命名“" + playlist.Name + "”",
                "输入新的播放列表名称。",
                playlist.Name,
                "保存",
                NameValidator(playlist.Id));
            if (name == null || string.Equals(name, playlist.Name, StringComparison.Ordinal)) return;
            try
            {
                Main.Library.RenamePlaylist(playlist.Id, name);
                RefreshAll();
            }
            catch (Exception ex)
            {
                MessageDialog.ShowError(OwnerWindow, "无法重命名播放列表", ex.Message);
            }
        }

        private void DeletePlaylistButton_Click(object sender, RoutedEventArgs e)
        {
            Playlist playlist = _selectedPlaylist;
            if (playlist == null) return;
            string message = "播放列表本身会被删除。列表中的壁纸仍然保留在素材库中，不会被删除。";
            if (playlist.ItemCount > 0) message += "\n\n当前列表包含 " + playlist.ItemCount + " 张壁纸。";
            bool confirmed = MessageDialog.ShowConfirm(
                OwnerWindow,
                "删除播放列表“" + playlist.Name + "”？",
                message,
                "删除",
                "取消",
                true);
            if (!confirmed) return;
            try
            {
                Main.Library.DeletePlaylist(playlist.Id);
                _selectedPlaylistId = null;
                RefreshAll();
            }
            catch (Exception ex)
            {
                MessageDialog.ShowError(OwnerWindow, "无法删除播放列表", ex.Message);
            }
        }

        private void AddWallpapersButton_Click(object sender, RoutedEventArgs e)
        {
            Playlist playlist = _selectedPlaylist;
            if (playlist == null) return;
            if (Main.Library.Wallpapers.Count == 0)
            {
                MessageDialog.ShowInfo(
                    OwnerWindow,
                    "素材库中还没有壁纸",
                    "请先在“壁纸库”导入本地壁纸，然后再把它们添加到播放列表。");
                return;
            }
            var existingIds = Main.Library.GetPlaylistItems(playlist.Id).Select(item => item.Id).ToList();
            var selected = WallpaperPickerDialog.Show(OwnerWindow, Main.Library, playlist.Name, existingIds);
            if (selected == null) return;
            try
            {
                Main.Library.SetPlaylistWallpapers(playlist.Id, selected);
            }
            catch (Exception ex)
            {
                MessageDialog.ShowError(OwnerWindow, "无法更新播放列表", ex.Message);
            }
        }

        private void RemoveFromPlaylistButton_Click(object sender, RoutedEventArgs e)
        {
            Playlist playlist = _selectedPlaylist;
            if (playlist == null) return;
            var button = sender as Button;
            string wallpaperId = button == null ? null : button.Tag as string;
            if (string.IsNullOrEmpty(wallpaperId)) return;
            try
            {
                Main.Library.RemoveFromPlaylist(playlist.Id, wallpaperId);
            }
            catch (Exception ex)
            {
                MessageDialog.ShowError(OwnerWindow, "无法从列表移除壁纸", ex.Message);
            }
        }
    }
}
