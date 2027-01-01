using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LiveWall.Core.Models;
using LiveWall.Core.Services;

namespace LiveWall.App.Dialogs
{
    public partial class PlaylistPickerDialog : ChromeWindow
    {
        private readonly LibraryService _library;
        private readonly HashSet<string> _selectedIds;

        internal PlaylistPickerDialog(LibraryService library, WallpaperItem wallpaper, IEnumerable<string> selectedIds)
        {
            InitializeComponent();
            _library = library;
            _selectedIds = new HashSet<string>(selectedIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            Title = "加入播放列表";
            SubtitleText.Text = "选择“" + wallpaper.Title + "”要加入的播放列表，可以同时选择多个。";
            ReloadPlaylists();
        }

        public List<string> Result { get; private set; }

        public static List<string> Show(Window owner, LibraryService library, WallpaperItem wallpaper, IEnumerable<string> selectedIds)
        {
            var dialog = new PlaylistPickerDialog(library, wallpaper, selectedIds) { Owner = owner };
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }

        private void ReloadPlaylists()
        {
            PlaylistStack.Children.Clear();
            List<Playlist> playlists = _library.GetPlaylists();
            foreach (Playlist playlist in playlists)
            {
                var checkBox = new CheckBox
                {
                    Tag = playlist.Id,
                    IsChecked = _selectedIds.Contains(playlist.Id),
                    Margin = new Thickness(0, 0, 0, 10),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                AutomationProperties.SetAutomationId(checkBox, "PlaylistChoice_" + playlist.Id);
                AutomationProperties.SetName(checkBox, playlist.Name);

                var content = new StackPanel { Orientation = Orientation.Horizontal };
                content.Children.Add(new TextBlock
                {
                    Text = playlist.Name,
                    FontSize = 13,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var count = new TextBlock
                {
                    Text = playlist.ItemCount + " 项",
                    FontSize = 11.5,
                    Margin = new Thickness(10, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                count.SetResourceReference(TextElement.ForegroundProperty, "Text3Brush");
                content.Children.Add(count);
                checkBox.Content = content;
                PlaylistStack.Children.Add(checkBox);
            }
            bool hasPlaylists = playlists.Count > 0;
            ListScroll.Visibility = hasPlaylists ? Visibility.Visible : Visibility.Collapsed;
            EmptyText.Visibility = hasPlaylists ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Dialog_Loaded(object sender, RoutedEventArgs e)
        {
            NewNameBox.Focus();
        }

        private void NewNameBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CreatePlaylist();
                e.Handled = true;
            }
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            CreatePlaylist();
        }

        private void CreatePlaylist()
        {
            string name = (NewNameBox.Text ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                ShowError("请输入播放列表名称。");
                return;
            }
            try
            {
                string id = _library.CreatePlaylist(name);
                _selectedIds.Add(id);
                NewNameBox.Text = string.Empty;
                ErrorText.Visibility = Visibility.Collapsed;
                ReloadPlaylists();
                // Ensure the just-created playlist is checked (also protects against library sorting).
                foreach (CheckBox box in PlaylistStack.Children.OfType<CheckBox>())
                {
                    if (string.Equals(box.Tag as string, id, StringComparison.OrdinalIgnoreCase)) box.IsChecked = true;
                }
                NewNameBox.Focus();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
            NewNameBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var selected = new List<string>();
            foreach (CheckBox box in PlaylistStack.Children.OfType<CheckBox>())
            {
                if (box.IsChecked == true) selected.Add(box.Tag as string);
            }
            Result = selected;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
