using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using LiveWall.Core;
using LiveWall.Core.Gallery;
using LiveWall.Core.Models;
using LiveWall.Core.Official;
using LiveWall.Core.Services;

namespace LiveWall.GalleryHarness
{
    internal static class Program
    {
        private static int _failures;
        private static int _checks;

        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length < 2)
            {
                Console.Error.WriteLine("Usage: LiveWall.GalleryHarness <data-dir> <pages-directory>");
                return 2;
            }
            string dataDir = Path.GetFullPath(args[0]);
            string galleryDir = Path.GetFullPath(args[1]);
            if (Directory.Exists(dataDir)) Directory.Delete(dataDir, true);
            AppPaths paths = AppPaths.Create(dataDir);
            paths.EnsureCreated();
            AppLog.Initialize(paths.LogDirectory);
            AppLog.Info("===== Gallery harness start =====");
            try
            {
                Run(paths, galleryDir);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FATAL " + ex);
            }
            Console.WriteLine("RESULT: " + (_failures == 0 ? "ALL CHECKS PASSED" : "FAILURES " + _failures) + " (" + _checks + " checks)");
            return _failures == 0 ? 0 : 1;
        }

        private static void Check(bool condition, string name)
        {
            _checks++;
            if (condition) Console.WriteLine("PASS  " + name);
            else
            {
                _failures++;
                Console.WriteLine("FAIL  " + name);
            }
        }

        private static void ExpectInvalid(Action action, string name)
        {
            _checks++;
            try
            {
                action();
                _failures++;
                Console.WriteLine("FAIL  " + name + " (no exception)");
            }
            catch (InvalidDataException)
            {
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FAIL  " + name + " (" + ex.GetType().Name + ": " + ex.Message + ")");
            }
        }

        private static void Run(AppPaths paths, string galleryDir)
        {
            var repository = new WallpaperRepository(paths);
            var library = new LibraryService(paths, repository);
            library.Initialize();
            string galleryPath = Path.Combine(galleryDir, "gallery.json");
            Check(File.Exists(galleryPath), "pages gallery.json exists");
            if (!File.Exists(galleryPath)) return;
            string json = File.ReadAllText(galleryPath, Encoding.UTF8);
            Uri catalogUri = new Uri(galleryPath);
            var service = new OnlineGalleryService(paths, library);
            OnlineGalleryCatalog catalog = service.LoadCatalogAsync(catalogUri, CancellationToken.None).GetAwaiter().GetResult();
            Check(catalog.Items.Count >= 1 && catalog.Items.Count <= 200, "online gallery exposes " + catalog.Items.Count + " items");
            Check(catalog.Items.All(item => !string.IsNullOrWhiteSpace(item.License)
                && !string.IsNullOrWhiteSpace(item.Source)
                && !string.IsNullOrWhiteSpace(item.Author)), "every item records license, source and author");
            Check(catalog.Items.All(item => item.ImageUrl.StartsWith("gallery/images/", StringComparison.Ordinal)
                && item.ThumbUrl.StartsWith("gallery/thumbs/", StringComparison.Ordinal)), "catalog uses relative same-site asset URLs");
            bool filesOk = true;
            foreach (OnlineGalleryItem item in catalog.Items)
            {
                string image = item.ImageUri.LocalPath;
                string thumb = item.ThumbUri.LocalPath;
                if (!File.Exists(image) || new FileInfo(image).Length != item.ImageSize
                    || !string.Equals(OfficialHash.ComputeFileSha256(image), item.ImageSha256, StringComparison.OrdinalIgnoreCase)
                    || !File.Exists(thumb))
                {
                    filesOk = false;
                    Console.WriteLine("  Missing or invalid gallery file: " + item.Id);
                }
            }
            Check(filesOk, "all gallery image files and thumbnails exist; images match declared size and SHA-256");
            Check(catalog.Items.Any(item => item.Id == "nature-wilderness" && item.License == "CC0-1.0"), "CC0 nature item is present");
            Check(catalog.Items.Any(item => item.Id == "cosmos-cosmic-cliffs"
                && item.License.Contains("NASA/ESA/CSA/STScI") && item.Author.Contains("STScI")), "Webb Cosmic Cliffs records NASA/ESA/CSA/STScI credit");

            ExpectInvalid(() => OnlineGalleryValidator.ParseCatalog(json.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 99"), catalogUri),
                "unsupported gallery schema is rejected");
            ExpectInvalid(() =>
            {
                OnlineGalleryCatalog copy = OnlineGalleryValidator.ParseCatalog(json, catalogUri);
                copy.Items[0].ImageSha256 = "not-a-sha";
                OnlineGalleryValidator.ValidateCatalog(copy, catalogUri);
            }, "invalid image SHA-256 is rejected");
            ExpectInvalid(() =>
            {
                OnlineGalleryCatalog copy = OnlineGalleryValidator.ParseCatalog(json, catalogUri);
                copy.Items[1].Id = copy.Items[0].Id;
                OnlineGalleryValidator.ValidateCatalog(copy, catalogUri);
            }, "duplicate gallery item id is rejected");
            ExpectInvalid(() =>
            {
                OnlineGalleryCatalog copy = OnlineGalleryValidator.ParseCatalog(json, catalogUri);
                copy.Items[0].ImageUrl = "file:///C:/Windows/win.ini";
                OnlineGalleryValidator.ValidateCatalog(copy, new Uri("https://zaqu-12.github.io/LiveWall/gallery.json"));
            }, "remote gallery cannot point an image at a local file");
            ExpectInvalid(() =>
            {
                OnlineGalleryCatalog copy = OnlineGalleryValidator.ParseCatalog(json, catalogUri);
                copy.Items[0].ImageUrl = "https://evil.example/image.jpg";
                OnlineGalleryValidator.ValidateCatalog(copy, new Uri("https://zaqu-12.github.io/LiveWall/gallery.json"));
            }, "remote gallery images must stay on the same site");

            OnlineGalleryCatalog fresh = OnlineGalleryValidator.ParseCatalog(json, catalogUri);
            OnlineGalleryItem geometry = fresh.Items.First(item => item.Id == "nature-color-geometry");
            OnlineGalleryItem daylight = fresh.Items.First(item => item.Id == "cosmos-earth-daylight");
            WallpaperItem first = service.DownloadAndImportAsync(geometry, (read, total) => { }, CancellationToken.None).GetAwaiter().GetResult();
            Check(first != null && first.Title == "彩色几何" && first.Source == "官方精选 · 在线图库" && first.IsOfficial,
                "download imports an item with its title and official-gallery source");
            Check(first != null && File.Exists(first.ThumbnailPath) && library.Wallpapers.Count == 1,
                "imported item has a thumbnail and appears in the library");
            WallpaperItem second = service.DownloadAndImportAsync(daylight, (read, total) => { }, CancellationToken.None).GetAwaiter().GetResult();
            Check(second != null && library.Wallpapers.Count == 2, "second item downloads and imports");
            WallpaperItem again = service.DownloadAndImportAsync(geometry, (read, total) => { }, CancellationToken.None).GetAwaiter().GetResult();
            Check(again != null && string.Equals(again.Id, first.Id, StringComparison.OrdinalIgnoreCase)
                && library.Wallpapers.Count == 2, "duplicate request resolves to the existing library item");
            Check(service.FindInLibrary(geometry) != null, "imported item is found by SHA-256");

            OnlineGalleryItem tampered = OnlineGalleryValidator.ParseCatalog(json, catalogUri).Items.First(item => item.Id == "nature-wilderness");
            tampered.ImageSha256 = new string('0', 64);
            ExpectInvalid(() => service.DownloadAndImportAsync(tampered, (read, total) => { }, CancellationToken.None).GetAwaiter().GetResult(),
                "SHA-256 mismatch rejects a download before import");
            Check(library.Wallpapers.Count == 2, "rejected download did not add an item to the library");
        }
    }
}
