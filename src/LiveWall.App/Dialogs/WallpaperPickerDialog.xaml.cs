using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using LiveWall.Core.Models;
using LiveWall.Core.Services;

namespace LiveWall.App.Dialogs
{
    public partial class WallpaperPickerDialog : ChromeWindow
    {
        private readonly List<WallpaperPickerItem> _items;

        internal WallpaperPickerDialog(LibraryService library, string playlistName, IEnumerable<string> selectedIds)
        {
            InitializeComponent();
            var selected = new HashSet<string>(selectedIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            _items = library.Wallpapers
                .OrderByDescending(item => item.ImportedAt)
                .Select(item => new WallpaperPickerItem(item, selected.Contains(item.Id)))
                .ToList();
            HeadingText.Text = "添加壁纸";
            DescriptionText.Text = "选择要保留在“" + playlistName + "”中的壁纸；取消勾选会从当前列表移除。";
            WallpaperItems.ItemsSource = _items;
            bool hasItems = _items.Count > 0;
            EmptyText.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
            SaveButton.IsEnabled = hasItems;
            if (!hasItems)
            {
                CancelButton.Content = "关闭";
                SaveButton.Content = "保存";
            }
        }

        public List<string> Result { get; private set; }

        public static List<string> Show(Window owner, LibraryService library, string playlistName, IEnumerable<string> selectedIds)
        {
            var dialog = new WallpaperPickerDialog(library, playlistName, selectedIds) { Owner = owner };
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            Result = _items.Where(item => item.IsChecked).Select(item => item.Item.Id).ToList();
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
