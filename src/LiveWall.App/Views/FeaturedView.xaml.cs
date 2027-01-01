using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using LiveWall.App.Dialogs;
using LiveWall.Core;
using LiveWall.Core.Official;

namespace LiveWall.App.Views
{
    public partial class FeaturedView : UserControl
    {
        private readonly ObservableCollection<OfficialPackCard> _cards = new ObservableCollection<OfficialPackCard>();
        private OfficialFeed _feed;
        private OfficialCheckResult _lastResult;
        private bool _busy;
        private bool _loaded;
        private bool _usingBundledFeed = true;

        public FeaturedView()
        {
            InitializeComponent();
            PacksList.ItemsSource = _cards;
            PacksEmpty.Visibility = Visibility.Visible;
        }

        private MainWindow Main
        {
            get { return (MainWindow)Window.GetWindow(this); }
        }

        internal void OnShown()
        {
            if (Main == null || _busy) return;
            if (!_loaded)
            {
                SetInitialBanner();
                var ignored = CheckForUpdatesAsync(false);
            }
            else
            {
                RefreshCards();
                UpdateInteraction();
            }
        }

        internal void OnFeedSourceChanged()
        {
            _feed = null;
            _lastResult = null;
            _loaded = false;
            _cards.Clear();
            PacksList.ItemsSource = null;
            PacksEmpty.Visibility = Visibility.Visible;
            SetInitialBanner();
            UpdateAppCard(null);
            UpdateInteraction();
        }

        internal void OnHidden()
        {
            // Official cards own decoded cover images and a WPF item container tree. Release them
            // when the page is not visible so a tray-minimized app does not keep that memory alive.
            if (_busy) return;
            _cards.Clear();
            PacksList.ItemsSource = null;
        }

        private async void CheckUpdatesButton_Click(object sender, RoutedEventArgs e)
        {
            await CheckForUpdatesAsync(true);
        }

        private async Task CheckForUpdatesAsync(bool explicitClick)
        {
            if (_busy || Main == null) return;
            _busy = true;
            CheckUpdatesButton.Content = "正在检查…";
            CheckUpdatesButton.IsEnabled = false;
            UpdateInteraction();
            SourceSummaryText.Text = _usingBundledFeed ? "内置离线目录" : "在线更新源";
            SourceStatusText.Text = "正在读取并校验静态目录…";
            SourceStatusText.SetResourceReference(TextBlock.ForegroundProperty, "AccentTextBrush");
            try
            {
                bool builtinOnly = Main.Settings.UseBuiltinOfficialFeed;
                string configured = (Main.Settings.OfficialFeedUrl ?? string.Empty).Trim();
                string defaultRemote = (Main.DefaultOfficialFeedUrl ?? string.Empty).Trim();
                string bundled = Main.BundledOfficialFeedPath;
                string reference;
                bool usingDefaultRemote = false;
                if (builtinOnly || (configured.Length == 0 && defaultRemote.Length == 0))
                {
                    reference = bundled;
                    _usingBundledFeed = true;
                }
                else if (configured.Length > 0)
                {
                    reference = configured;
                    _usingBundledFeed = false;
                }
                else
                {
                    reference = defaultRemote;
                    usingDefaultRemote = true;
                    _usingBundledFeed = false;
                }

                OfficialCheckResult result;
                try
                {
                    result = await Main.Official.CheckForUpdatesAsync(reference, CancellationToken.None);
                }
                catch (Exception first) when (usingDefaultRemote)
                {
                    AppLog.Warn("Default online official feed unavailable; falling back to bundled feed: " + first.Message);
                    result = await Main.Official.CheckForUpdatesAsync(bundled, CancellationToken.None);
                    _usingBundledFeed = true;
                    result.Warning = "无法连接在线官方源，已使用内置离线目录：" + first.Message;
                }
                _feed = result.Feed;
                _lastResult = result;
                _loaded = true;
                AppLog.Info("Official catalog checked. Packs: " + result.Feed.Packs.Count
                    + "; usedCache: " + result.UsedCache
                    + "; appLatest: " + result.Feed.App.LatestVersion
                    + "; source: " + (result.UsedCache ? "cache" : _usingBundledFeed ? "bundled-feed" : "online-feed")
                    + "; warning: " + (result.Warning ?? "(none)"));
                RefreshCards();
                UpdateBanner(result);
                UpdateAppCard(result.Feed.App);
                var covers = _cards.ToList();
                var ignored = LoadCoversAsync(covers, !result.UsedCache);
            }
            catch (OperationCanceledException)
            {
                SourceStatusText.Text = "检查已取消。";
            }
            catch (Exception ex)
            {
                AppLog.Error("Official catalog check failed", ex);
                SourceStatusText.Text = "检查失败：" + ex.Message;
                SourceStatusText.SetResourceReference(TextBlock.ForegroundProperty, "DangerBrush");
                if (explicitClick && Window.GetWindow(this) != null)
                {
                    MessageDialog.ShowError(Window.GetWindow(this), "无法检查更新", ex.Message);
                }
            }
            finally
            {
                _busy = false;
                CheckUpdatesButton.Content = "检查更新";
                CheckUpdatesButton.IsEnabled = true;
                UpdateInteraction();
                if (!IsVisible) OnHidden();
            }
        }

        private void SetInitialBanner()
        {
            if (Main == null) return;
            string configured = (Main.Settings.OfficialFeedUrl ?? string.Empty).Trim();
            string defaultRemote = (Main.DefaultOfficialFeedUrl ?? string.Empty).Trim();
            if (Main.Settings.UseBuiltinOfficialFeed || (configured.Length == 0 && defaultRemote.Length == 0))
            {
                _usingBundledFeed = true;
                SourceSummaryText.Text = "内置离线目录";
                SourceDetailText.Text = "使用随程序提供的静态目录，无需联网即可体验下载、校验、导入与离线缓存。";
                SourceStatusText.Text = "等待检查内置目录";
            }
            else if (configured.Length > 0)
            {
                _usingBundledFeed = false;
                SourceSummaryText.Text = "自定义在线更新源";
                SourceDetailText.Text = configured;
                SourceStatusText.Text = "等待检查该更新源";
            }
            else
            {
                _usingBundledFeed = false;
                SourceSummaryText.Text = "LiveWall 官方在线源";
                SourceDetailText.Text = defaultRemote + " · 无法联网时自动回退到内置离线目录";
                SourceStatusText.Text = "等待检查在线官方源";
            }
            SourceStatusText.SetResourceReference(TextBlock.ForegroundProperty, "Text3Brush");
        }

        private void UpdateBanner(OfficialCheckResult result)
        {
            SourceSummaryText.Text = _usingBundledFeed
                ? "内置离线目录"
                : string.IsNullOrWhiteSpace(Main.Settings.OfficialFeedUrl) ? "LiveWall 官方在线源" : "自定义在线更新源";
            SourceDetailText.Text = _usingBundledFeed
                ? "使用随程序提供的静态目录，无需联网即可体验下载、校验、导入与离线缓存。可在设置中填写 HTTPS 更新源。"
                : result.FeedUri;
            if (!string.IsNullOrEmpty(result.Warning))
            {
                SourceStatusText.Text = result.Warning;
                SourceStatusText.SetResourceReference(TextBlock.ForegroundProperty, "AccentTextBrush");
            }
            else
            {
                SourceStatusText.Text = "上次检查：" + result.CheckedAtLocal.ToString("yyyy-MM-dd HH:mm:ss")
                    + " · 目录已校验 · " + result.Feed.Packs.Count + " 个壁纸包";
                SourceStatusText.SetResourceReference(TextBlock.ForegroundProperty, "Text3Brush");
            }
        }

        private void RefreshCards()
        {
            if (_feed == null) return;
            _cards.Clear();
            if (!ReferenceEquals(PacksList.ItemsSource, _cards)) PacksList.ItemsSource = _cards;
            foreach (OfficialPack pack in _feed.Packs)
            {
                var card = new OfficialPackCard(pack);
                string cachedCover = Main.Official.GetCachedCoverPath(pack);
                if (!string.IsNullOrEmpty(cachedCover)) card.CoverImagePath = cachedCover;
                UpdateCardState(card);
                _cards.Add(card);
            }
            PacksEmpty.Visibility = _cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateCardState(OfficialPackCard card)
        {
            OfficialPack pack = card.Pack;
            InstalledPackRecord record = Main.Official.GetInstalledRecord(pack.Id);
            bool present = record != null && Main.Official.IsRecordPresent(record);
            bool sameVersion = record != null && string.Equals(record.Version, pack.Version, StringComparison.OrdinalIgnoreCase);
            bool updateAvailable = record != null && OfficialFeedValidator.IsNewerVersion(pack.Version, record.Version);
            bool cached = Main.Official.HasUsableCachedPackage(pack);
            string badge;
            string action;
            if (sameVersion && present)
            {
                badge = "已安装";
                action = "重新导入";
            }
            else if (updateAvailable)
            {
                badge = "可更新";
                action = "更新到 " + pack.Version;
            }
            else if (sameVersion && !present)
            {
                badge = "需重新导入";
                action = "重新导入";
            }
            else if (cached)
            {
                badge = "已缓存";
                action = "离线导入";
            }
            else
            {
                badge = "未安装";
                action = "下载并导入";
            }
            string cacheText = cached
                ? "已缓存 · 可离线导入"
                : "下载大小 " + FormatBytes(pack.PackageSize);
            if (record != null && !string.IsNullOrWhiteSpace(record.Version))
            {
                cacheText += "\n已安装版本 " + record.Version;
            }
            card.SetState(badge, action, cacheText);
            card.SetInteractionEnabled(!_busy);
        }

        private void UpdateAppCard(OfficialAppUpdate app)
        {
            if (app == null)
            {
                AppStatusBadge.Text = "等待检查";
                AppVersionLine.Text = "当前版本 " + CurrentVersionText();
                AppReleaseNotesText.Text = "检查更新后可查看版本说明和下载页地址。";
                OpenDownloadPageButton.IsEnabled = false;
                return;
            }
            string current = CurrentVersionText();
            bool newer = OfficialFeedValidator.IsNewerVersion(app.LatestVersion, current);
            bool currentNewer = OfficialFeedValidator.IsNewerVersion(current, app.LatestVersion);
            AppStatusBadge.Text = newer ? "可更新" : currentNewer ? "当前版本较新" : "已是最新";
            string line = "当前版本 " + current + " · 目录最新 " + app.LatestVersion;
            if (!string.IsNullOrWhiteSpace(app.PublishedAt)) line += " · 发布日期 " + app.PublishedAt;
            AppVersionLine.Text = line;
            AppReleaseNotesText.Text = string.IsNullOrWhiteSpace(app.ReleaseNotes) ? "此版本没有提供额外说明。" : app.ReleaseNotes;
            OpenDownloadPageButton.IsEnabled = !string.IsNullOrWhiteSpace(app.DownloadPageUrl);
        }

        private async Task LoadCoversAsync(List<OfficialPackCard> cards, bool allowNetwork)
        {
            foreach (OfficialPackCard card in cards)
            {
                try
                {
                    string cached = Main.Official.GetCachedCoverPath(card.Pack);
                    if (!string.IsNullOrEmpty(cached))
                    {
                        card.CoverImagePath = cached;
                        continue;
                    }
                    if (!allowNetwork) continue;
                    string path = await Main.Official.EnsureCoverAsync(card.Pack, CancellationToken.None);
                    if (!string.IsNullOrEmpty(path)) card.CoverImagePath = path;
                }
                catch (Exception ex)
                {
                    AppLog.Warn("Could not load official cover for " + card.Pack.Id + ": " + ex.Message);
                }
            }
        }

        private async void PackActionButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var card = button == null ? null : button.DataContext as OfficialPackCard;
            if (card == null || _busy || Main == null) return;
            _busy = true;
            card.IsBusy = true;
            card.ProgressPercent = 0;
            card.ProgressText = "准备下载…";
            UpdateInteraction();
            bool succeeded = false;
            try
            {
                OfficialInstallResult result = await Main.Official.InstallPackAsync(
                    card.Pack,
                    new InlineProgress(card),
                    CancellationToken.None);
                succeeded = true;
                RefreshCards();
                Main.CollectTemporaryMemory("official pack import");
                string message;
                if (result.Updated)
                {
                    message = "“" + card.Pack.Name + "”已更新到 " + card.Pack.Version + "。\n\n"
                        + "新增 " + result.ImportedCount + " 张，跳过 " + result.DuplicateCount + " 张已存在素材。"
                        + "\n旧版本素材保留在素材库中，不会被删除。";
                }
                else
                {
                    string headline = result.UsedCachedPackage
                        ? "“" + card.Pack.Name + "” " + card.Pack.Version + " 已通过本地缓存校验。"
                        : "“" + card.Pack.Name + "” " + card.Pack.Version + " 已下载并通过校验。";
                    message = headline + "\n\n"
                        + "新增 " + result.ImportedCount + " 张壁纸，跳过 " + result.DuplicateCount + " 张已存在素材。"
                        + (result.UsedCachedPackage ? "\n本次使用本地离线缓存，无需重新下载。" : string.Empty);
                }
                AppLog.Info("Official pack UI import completed: " + card.Pack.Id + " " + card.Pack.Version
                    + "; imported=" + result.ImportedCount + "; duplicates=" + result.DuplicateCount
                    + "; updated=" + result.Updated + "; cached=" + result.UsedCachedPackage);
                if (Window.GetWindow(this) != null)
                {
                    MessageDialog.ShowInfo(Window.GetWindow(this), result.Updated ? "壁纸包已更新" : "壁纸包已导入", message);
                }
            }
            catch (OperationCanceledException)
            {
                AppLog.Info("Official pack import cancelled: " + card.Pack.Id + " " + card.Pack.Version);
            }
            catch (Exception ex)
            {
                AppLog.Error("Official pack UI import failed: " + card.Pack.Id + " " + card.Pack.Version, ex);
                RefreshCards();
                if (Window.GetWindow(this) != null)
                {
                    MessageDialog.ShowError(Window.GetWindow(this), "无法导入壁纸包", ex.Message);
                }
            }
            finally
            {
                _busy = false;
                card.IsBusy = false;
                if (succeeded) RefreshCards();
                UpdateInteraction();
                if (!IsVisible) OnHidden();
            }
        }

        private void OpenDownloadPageButton_Click(object sender, RoutedEventArgs e)
        {
            if (_feed == null || _feed.App == null || string.IsNullOrWhiteSpace(_feed.App.DownloadPageUrl)) return;
            try
            {
                Uri uri = new Uri(_feed.App.DownloadPageUrl, UriKind.Absolute);
                if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(uri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("不支持的下载页地址协议。");
                }
                Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true });
                AppLog.Info("Opened app download page: " + uri.AbsoluteUri);
            }
            catch (Exception ex)
            {
                AppLog.Error("Could not open app download page", ex);
                if (Window.GetWindow(this) != null)
                {
                    MessageDialog.ShowError(Window.GetWindow(this), "无法打开下载页", ex.Message);
                }
            }
        }

        private void UpdateInteraction()
        {
            if (CheckUpdatesButton != null) CheckUpdatesButton.IsEnabled = !_busy;
            foreach (OfficialPackCard card in _cards) card.SetInteractionEnabled(!_busy);
            if (OpenDownloadPageButton != null)
            {
                OpenDownloadPageButton.IsEnabled = _feed != null && _feed.App != null
                    && !string.IsNullOrWhiteSpace(_feed.App.DownloadPageUrl);
            }
        }

        private static string CurrentVersionText()
        {
            Version version = typeof(App).Assembly.GetName().Version;
            return version == null ? "1.0.0" : version.Major + "." + version.Minor + "." + Math.Max(0, version.Build);
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB";
            return Math.Max(1, (long)Math.Round(bytes / 1024.0)).ToString(System.Globalization.CultureInfo.InvariantCulture) + " KB";
        }

        private sealed class InlineProgress : IProgress<OfficialProgress>
        {
            private readonly OfficialPackCard _card;

            public InlineProgress(OfficialPackCard card)
            {
                _card = card;
            }

            public void Report(OfficialProgress value)
            {
                if (value == null) return;
                _card.ProgressPercent = value.Percent;
                _card.ProgressText = value.Message;
            }
        }
    }
}
