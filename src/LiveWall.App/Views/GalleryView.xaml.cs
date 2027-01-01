using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using LiveWall.Core;
using LiveWall.Core.Gallery;
using LiveWall.Core.Models;
using LiveWall.Core.Official;

namespace LiveWall.App.Views
{
    public partial class GalleryView : UserControl
    {
        private readonly ObservableCollection<GalleryCard> _cards = new ObservableCollection<GalleryCard>();
        private OnlineGalleryService _service;
        private string _loadedUrl;
        private bool _loading;
        private bool _loaded;

        public GalleryView()
        {
            InitializeComponent();
            GalleryItems.ItemsSource = _cards;
            GalleryEmpty.Visibility = Visibility.Collapsed;
        }

        private MainWindow Main
        {
            get { return (MainWindow)Window.GetWindow(this); }
        }

        internal void OnShown()
        {
            if (Main == null || _loading) return;
            var ignored = OnShownAsync();
        }

        private async Task OnShownAsync()
        {
            MainWindow main = Main;
            if (main == null) return;
            string currentUrl = ResolveGalleryUrl(main);
            if (!_loaded || !string.Equals(currentUrl, _loadedUrl, StringComparison.OrdinalIgnoreCase))
            {
                await LoadAsync(currentUrl);
            }
            else
            {
                RefreshCardStates();
                RefreshRefreshButton();
            }
        }

        private OnlineGalleryService GetService(MainWindow main)
        {
            if (_service == null) _service = new OnlineGalleryService(main.Paths, main.Library);
            return _service;
        }

        private string ResolveGalleryUrl(MainWindow main)
        {
            if (main.Settings.UseBuiltinOfficialFeed) return string.Empty;
            string configured = (main.Settings.OfficialFeedUrl ?? string.Empty).Trim();
            string raw = configured.Length > 0 ? configured : (main.DefaultOfficialFeedUrl ?? string.Empty).Trim();
            if (raw.Length == 0) return string.Empty;
            try
            {
                Uri feedUri = OfficialFeedValidator.NormalizeFeedUri(raw);
                return new Uri(feedUri, "gallery.json").AbsoluteUri;
            }
            catch
            {
                return string.Empty;
            }
        }

        private async Task LoadAsync(string galleryUrl)
        {
            if (_loading || Main == null) return;
            _loading = true;
            _loadedUrl = galleryUrl ?? string.Empty;
            _loaded = false;
            _cards.Clear();
            GalleryEmpty.Visibility = Visibility.Collapsed;
            RefreshRefreshButton();
            SetLoadingState(galleryUrl);
            try
            {
                if (string.IsNullOrEmpty(galleryUrl))
                {
                    _loaded = true;
                    ShowUnavailable(
                        "在线图库不可用",
                        "设置中已选择“仅使用内置离线目录（不联网检查更新）”，或尚未配置官方在线源。取消该选项并确保官方源地址可用后，点击“刷新图库”。");
                    return;
                }
                MainWindow main = Main;
                if (main == null) return;
                Uri uri;
                if (!Uri.TryCreate(galleryUrl, UriKind.Absolute, out uri))
                {
                    throw new InvalidOperationException("在线图库地址无效。");
                }
                OnlineGalleryCatalog catalog = await GetService(main).LoadCatalogAsync(uri, CancellationToken.None);
                if (Main == null) return;
                foreach (OnlineGalleryItem item in catalog.Items)
                {
                    _cards.Add(new GalleryCard(item));
                }
                _loaded = true;
                RefreshCardStates();
                GalleryStatusText.Text = "在线图库 · 开放许可壁纸";
                GalleryDetailText.Text = "共 " + _cards.Count + " 张图片，按需下载。点击“设为桌面”会下载、校验并加入壁纸库后立即应用；也可以选择“仅下载到壁纸库”。来源：" + galleryUrl;
                AppLog.Info("Online gallery page loaded. Items: " + _cards.Count + "; url: " + galleryUrl);
            }
            catch (Exception ex)
            {
                AppLog.Error("Online gallery page failed to load", ex);
                _loaded = false;
                _cards.Clear();
                GalleryEmpty.Visibility = Visibility.Visible;
                GalleryStatusText.Text = "无法加载在线图库";
                GalleryDetailText.Text = ex.Message;
                GalleryEmptyText.Text = "无法加载在线图库：" + ex.Message + " 点击“刷新图库”重试。";
            }
            finally
            {
                _loading = false;
                RefreshRefreshButton();
            }
        }

        private void SetLoadingState(string galleryUrl)
        {
            GalleryStatusText.Text = "正在加载在线图库…";
            GalleryDetailText.Text = string.IsNullOrEmpty(galleryUrl)
                ? "正在检查官方更新源配置…"
                : "正在读取并校验静态目录：" + galleryUrl;
        }

        private void ShowUnavailable(string summary, string detail)
        {
            GalleryStatusText.Text = summary;
            GalleryDetailText.Text = detail;
            GalleryEmpty.Visibility = Visibility.Visible;
            GalleryEmptyText.Text = detail;
        }

        private void RefreshCardStates()
        {
            MainWindow main = Main;
            if (main == null) return;
            OnlineGalleryService service = GetService(main);
            foreach (GalleryCard card in _cards)
            {
                card.SetInLibrary(service.FindInLibrary(card.Item) != null);
            }
        }

        private void RefreshRefreshButton()
        {
            RefreshGalleryButton.IsEnabled = !_loading && !_cards.Any(card => card.IsBusy);
        }

        private async void RefreshGalleryButton_Click(object sender, RoutedEventArgs e)
        {
            if (_loading || Main == null || _cards.Any(card => card.IsBusy)) return;
            await LoadAsync(ResolveGalleryUrl(Main));
        }

        private async void SetDesktopButton_Click(object sender, RoutedEventArgs e)
        {
            await RunCardAsync(sender, true);
        }

        private async void DownloadOnlyButton_Click(object sender, RoutedEventArgs e)
        {
            await RunCardAsync(sender, false);
        }

        private async Task RunCardAsync(object sender, bool applyToDesktop)
        {
            MainWindow main = Main;
            var element = sender as FrameworkElement;
            var card = element == null ? null : element.DataContext as GalleryCard;
            if (main == null || card == null || card.IsBusy) return;
            card.SetStatus(string.Empty);
            card.SetProgress(0, "正在准备下载…");
            card.SetBusy(true);
            RefreshRefreshButton();
            try
            {
                Action<long, long> report = (received, total) =>
                {
                    double percent = total > 0 ? Math.Min(100, (received * 100.0) / total) : 0;
                    string text = "正在下载… " + ((int)Math.Round(percent)) + "%";
                    Action update = () => card.SetProgress(percent, text);
                    if (Dispatcher.CheckAccess()) update();
                    else Dispatcher.BeginInvoke(new Action(() => update()));
                };
                WallpaperItem item = await GetService(main).DownloadAndImportAsync(card.Item, report, CancellationToken.None);
                card.SetBusy(false);
                RefreshCardStates();
                if (applyToDesktop)
                {
                    if (string.IsNullOrEmpty(main.SelectedDisplayId) || main.Displays.Count == 0)
                    {
                        card.SetStatus("已下载并加入壁纸库；当前没有可用显示器，请在壁纸库中手动设为桌面。");
                    }
                    else
                    {
                        main.ApplyWallpaper(item);
                        card.SetStatus("已设为当前显示器的桌面壁纸。");
                    }
                }
                else
                {
                    card.SetStatus("已下载并加入壁纸库。可在壁纸库中选择“设为壁纸”。");
                }
                AppLog.Info("Online gallery action completed. item: " + card.Item.Id + "; apply: " + applyToDesktop);
            }
            catch (Exception ex)
            {
                card.SetBusy(false);
                RefreshCardStates();
                card.SetStatus("失败：" + ex.Message);
                AppLog.Error("Online gallery action failed for '" + card.Item.Id + "'", ex);
            }
            finally
            {
                RefreshRefreshButton();
            }
        }
    }
}
