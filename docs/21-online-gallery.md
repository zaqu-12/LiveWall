# 在线图库与按需下载（LiveWall 1.0.0）

在线图库让下载 LiveWall 的每个用户都能相册式浏览开放许可壁纸，只下载自己看中的图片，而安装包本身不必内嵌大体积图片。当前图库包含 **119 张静态壁纸**（不含动态 WebM），由官方 GitHub Pages 提供：保留初始 17 张自然/宇宙图片，并新增 18 张动漫/二次元、4 张中国古风、20 张科幻、20 张机械、20 张人物与 20 张风景。

## 1. 用户使用流程

1. 安装并打开 LiveWall，点击主界面左侧 **“在线图库”**。
2. 页面从官方静态站读取 `gallery.json`，显示当前全部卡片（现为 119 张，带缩略图、标题、说明、尺寸、许可、来源和作者）。
3. 点击某张卡片的 **“下载并设为桌面”**：
   - 按需下载该图片到本机缓存；
   - 核对文件大小与 `imageSha256`；
   - 作为“官方精选 · 在线图库”导入本机壁纸库并生成缩略图；
   - 调用现有壁纸播放路径应用到当前显示器。
4. 也可以点击 **“仅下载到壁纸库”**：只下载、校验和导入，不切换桌面；之后在“壁纸库”选择“设为壁纸”。
5. 已下载的卡片会显示“已在壁纸库 / 设为桌面”，不必重复下载；同一图片按 SHA-256 去重。

如果用户已在设置中选择“仅使用内置离线目录（不联网检查更新）”，或尚未配置官方在线源，在线图库会提示不可用；已导入壁纸库的图片仍可正常使用。离线浏览缩略图和离线下载尚未实现。

## 2. 清单与文件

- 仓库源素材：`release-assets/OpenGallery/`（`nature/` 10 张、`cosmos/` 7 张、`anime/` 18 张、`guofeng/` 4 张、`scifi/` 20 张、`mechanical/` 20 张、`people/` 20 张、`landscape/` 20 张、`catalog.json`、`CREDITS.md`）。完整图片 **不进入安装包或便携 ZIP**。
- 生成资源：`gallery-site/gallery.json`、`gallery-site/thumbs/*.jpg`（640×360 缩略图），由 `scripts/build-gallery.py` 生成并提交。
- Pages 发布产物：`release-site/gallery.json`、`release-site/gallery/thumbs/`、`release-site/gallery/images/`（当前共 119 张完整图片）、`OPEN-GALLERY-CREDITS.md`。图片从 `release-assets/OpenGallery` 的全部子目录复制而来，`release-site/gallery/images/` 不提交 Git；GitHub Actions 在部署前复制所有分类目录。
- 应用内 URL：在线图库清单地址从官方 feed 地址派生（同一路径下的 `gallery.json`）。默认官方源为 Pages 时即 `https://zaqu-12.github.io/LiveWall/gallery.json`；使用自定义官方源时派生自该源；仅内置离线模式禁用在线图库。

`gallery.json` 字段：`schemaVersion=1`、`generatedAt`、`items[]`，每个条目含 `id`、`title`、`description`、`imageUrl`、`imageSize`、`imageSha256`、`thumbUrl`、`width`、`height`、`license`、`source`、`author`。

## 3. 安全与完整性

- 应用端 `LiveWall.Core.Gallery.OnlineGalleryValidator` 校验清单版本、条目数上限（200）、ID 唯一性与格式、标题/说明/许可/来源长度、图片扩展名（JPG/JPEG/PNG）、正尺寸与大小上限（25 MB）、SHA-256 格式。
- 远程目录中的图片与缩略图必须与目录同源（同主机、同协议），远程目录不得指向 `file:`；本地文件目录仅供测试/开发。
- 完整图片下载后先核对文件大小与 SHA-256，再写入本地缓存并导入；不满足即删除临时文件，不加入壁纸库。失败不会留下部分导入（导入继续使用官方包的全有或全无路径）。
- 缩略图只用于展示，由 WPF 从同一官方站点加载；真正入库的图片始终经过大小与 SHA-256 校验。
- 不设账号、不上传用户素材、不运行自建后端。已下载的完整图片缓存位于 `%LocalAppData%\LiveWall\GalleryCache`，可在不需要时手动清理；清理后对应条目会重新下载。

## 4. 内容与许可

- 初始 17 张：10 张 Wikimedia Commons 山野、湖泊、海岸、沙丘、星空与抽象摄影（9 张 CC0 1.0，1 张 Public Domain）、6 张 NASA Image and Video Library / NASA JSC 图像（公有领域），以及 1 张韦布空间望远镜“宇宙悬崖”（署名 NASA, ESA, CSA, STScI）。
- 新增 102 张全部来自 Wikimedia Commons：18 张动漫/二次元（含 6 张 AI 生成）、4 张中国古风（敦煌壁画、青山白云扇面、女史箴图、西游记长廊彩画，均为 Public Domain）、20 张科幻（含 7 张 AI 生成）、20 张机械、20 张人物（公有领域/CC0 肖像画，不使用现代真人照片）与 20 张风景。许可包括 CC0 1.0、CC BY 2.0/3.0/4.0、CC BY-SA 2.0/2.5 CA/3.0/4.0 与 Public Domain。
- 逐项作者、许可证、来源链接、处理方式与文件 SHA-256 见 `release-assets/OpenGallery/CREDITS.md`；Pages 站点另提供 `OPEN-GALLERY-CREDITS.md`，应用卡片同时显示作者、来源与许可。再分发这些图片时请保留署名与许可信息。
- 目前不包含动态 WebM。维护者本机个人素材库中的动态太阳耀斑 WebM 不属于随软件分发的在线图库。

## 5. 构建、生成与发布

所需：Python 3 + Pillow（仅生成时）。在仓库根目录：

```powershell
python scripts\build-gallery.py
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-pages.ps1
```

`build-gallery.py` 支持 1–200 项和任意分类子目录，重建 `gallery-site/`；`build-pages.ps1` 重建 `release-site/`，包括 `gallery.json`、当前 119 张缩略图和 119 张完整图片。GitHub Pages 工作流会从 `release-assets/OpenGallery` 复制所有分类目录的完整图片到 `release-site/gallery/images` 后上传 `release-site`。

应用与安装包：`scripts/build-release.ps1` 只打包应用输出、3 个内置官方包、示例素材与文档，**不会**自动复制 `release-assets/OpenGallery`；安装包应保持在约 40 MB 量级。验证：

```powershell
dotnet restore tests\LiveWall.GalleryHarness\LiveWall.GalleryHarness.csproj
dotnet build tests\LiveWall.GalleryHarness\LiveWall.GalleryHarness.csproj -c Release --no-restore
tests\LiveWall.GalleryHarness\bin\Release\net48\LiveWall.GalleryHarness.exe `
  "$env:TEMP\livewall-gallery-test" "release-site"
```

测试应输出 `RESULT: ALL CHECKS PASSED (19 checks)`：覆盖清单/图片/缩略图与 SHA-256、许可署名、非法 schema/哈希/重复 ID/跨站与本地文件 URL 拒绝、下载导入、重复请求复用、SHA-256 篡改拒绝。

## 6. 实现位置

- Core：`src/LiveWall.Core/Gallery/OnlineGalleryModels.cs`、`OnlineGalleryValidator.cs`、`OnlineGalleryService.cs`。
- App：`src/LiveWall.App/Views/GalleryView.xaml(.cs)`、`GalleryCard.cs`、`Converters/ImageUrlConverter.cs`；`MainWindow` 新增 `NavGallery` 与 `GalleryPage`。
- 生成/部署：`scripts/build-gallery.py`、`scripts/build-pages.ps1`、`.github/workflows/pages.yml`。
- 测试与证据：`tests/LiveWall.GalleryHarness/`、`docs/evidence/stage-5/gallery-harness.txt`、`online-gallery-ui-session.txt`。

## 7. 限制与后续

- 在线图库要求网络访问官方页面；没有离线目录回退或后台自动更新，缩略图也会在每次打开页面时从官方站点加载。
- 仅包含静态图片；动态 WebM 不在分发包中。新增图片统一转换为最长边不超过 2560 像素的 JPEG（初始 17 张保持不变）；后续如有需要可在不增加安装包体积的前提下扩展视频/GIF 类型与离线缓存。
- Windows 11、多显示器、不同 DPI/GPU 仍未真机验证。
