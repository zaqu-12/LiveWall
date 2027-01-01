# 参与 LiveWall

感谢你愿意改进 LiveWall。项目当前优先保证 Windows 10/11 x64 上的本地壁纸播放、素材库、显示器配置、官方精选与更新检查稳定可靠。

## 许可证

LiveWall 主体代码以 **GNU GPL v3.0** 发布，完整文本见 [LICENSE](LICENSE)。提交贡献即表示你有权提交该内容，并同意它按 GPL-3.0 纳入本项目。不要提交来源不明、许可证不兼容或许可证未记录到 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) 的代码、图片、字体、视频或测试素材。

## 环境

- Windows 10/11 x64；运行应用需要 .NET Framework 4.8。
- 构建使用 .NET SDK 10（见 `global.json`）；项目目标仍为 `net48`。
- 生成原创测试图片/官方静态内容需要 Python 3 + Pillow。
- 制作安装包需要 Inno Setup 6（仅开发/发布用，不随程序分发）。
- 可选：.NET SDK 会从 NuGet 获取引用程序集、LibVLCSharp、SQLite 等包。

## 构建

在仓库根目录：

先还原并构建应用（Core 会随项目引用一起构建）：

```powershell
dotnet restore src\LiveWall.App\LiveWall.App.csproj
dotnet build src\LiveWall.App\LiveWall.App.csproj -c Release --no-restore
```

再还原并构建要运行的测试工程（把 `<Harness>` 替换为 `Stage4Harness`、`GalleryHarness`、`Stage3Harness`、`Stage2Harness` 或 `FullscreenProbe`）：

```powershell
dotnet restore tests\LiveWall.<Harness>\LiveWall.<Harness>.csproj
dotnet build tests\LiveWall.<Harness>\LiveWall.<Harness>.csproj -c Release --no-restore
```

应用输出在 `src/LiveWall.App/bin/Release/net48/`。直接运行时程序需要普通可写目录和桌面访问权限；如果工作区目录带有低完整性标签，请复制到普通用户目录再运行。发布说明中的安装包与便携包由维护者构建，不把 `bin/`、`obj/`、`pdb` 或本机日志提交到仓库。

## 自动测试

先构建，再运行对应可执行文件。测试会把数据写入你传入的临时目录；不要指向自己的素材库。

```powershell
# 第 4 阶段：目录、下载、校验、缓存、更新与回滚（87 项）
tests\LiveWall.Stage4Harness\bin\Release\net48\LiveWall.Stage4Harness.exe `
  "$env:TEMP\livewall-stage4-test" "src\LiveWall.App\OfficialFeed"

# 在线图库（19 项；需要先生成 release-site，见 scripts/build-pages.ps1）
tests\LiveWall.GalleryHarness\bin\Release\net48\LiveWall.GalleryHarness.exe `
  "$env:TEMP\livewall-gallery-test" "release-site"

# 第 3 阶段回归（64 项；不需要外部素材）
tests\LiveWall.Stage3Harness\bin\Release\net48\LiveWall.Stage3Harness.exe

# 第 2 阶段回归（68 项；使用仓库自带夹具）
tests\LiveWall.Stage2Harness\bin\Release\net48\LiveWall.Stage2Harness.exe `
  "$env:TEMP\livewall-stage2-test" "tests\fixtures\stage2"
```

四个控制台程序最后应输出 `RESULT: ALL CHECKS PASSED`（Stage 4 报 87 项、在线图库报 19 项）。它们的平台目标均为 x64；`Stage4Harness` 自带仅监听回环地址的测试服务器，不会访问外部网络；`GalleryHarness` 使用本地 `release-site` 文件验证按需下载导入，不访问公网。

## 内容与脚本

- `scripts/generate-stage4-feed.py` 是官方精选静态内容的生成源：读取 `tests/fixtures/stage2` 中的 Big Buck Bunny 夹具和内置绘制函数，重建 `src/LiveWall.App/OfficialFeed` 下的图片/GIF、封面、`pack.json`、ZIP 与 `feed.json`。运行前请安装 Pillow。
- `scripts/build-gallery.py` 读取 `release-assets/OpenGallery/catalog.json`、当前 119 张静态图（1–200 项、按子目录分类）和 `CREDITS.md`，生成 `gallery-site/gallery.json` 与 640×360 缩略图。在线图库完整图片留在 `release-assets/OpenGallery`，**不进入安装包**；`scripts/build-pages.ps1` 会把全部图片分类目录与缩略图一起放入 Pages 站点，并复制公开署名文件 `OPEN-GALLERY-CREDITS.md`。修改图库后依次运行 `build-gallery.py`、`build-pages.ps1`，并按需重新打包安装包。
- `scripts/generate-stage2-samples.py` 与本项目其他生成脚本的默认输出相对于仓库根目录；本机 `test-assets`、`logs`、`artifacts` 不进版本库。
- 官方包的版本、文件清单与 SHA-256 由生成脚本统一写入；不要手工改 ZIP 中的媒体文件而不更新清单与哈希。

## 代码结构

- `src/LiveWall.Core`：模型、SQLite 仓储、素材库/播放列表、设置、第 4 阶段 `Official` 下载校验服务与 `Gallery` 在线图库清单/校验/按需下载服务。尽量不依赖 WPF，便于自动测试。
- `src/LiveWall.App`：WPF 界面、LibVLC/图片/GIF 桌面宿主、托盘、显示器/官方页/在线图库/设置页。
- `tests/`：Stage2/3/4、在线图库自动回归与开发用全屏探针；`tests/fixtures` 是固定测试素材。
- `docs/`：需求、界面设计、阶段验收/报告、运行说明和证据。
- `scripts/`：素材/静态目录生成和性能测量。

## 修改约定

- 保持现有深色/浅色/跟随系统主题、中文界面、现有控件 AutomationId 与键盘可达性。
- 新功能要同时更新相关自动测试、验收/运行说明和证据；涉及第三方组件、素材或新依赖时更新许可证与 `THIRD-PARTY-NOTICES.md`。
- 新增文档、脚本和证据时不得包含凭据、令牌、个人文件或未授权素材；测试证据应脱敏或只保留验证相关摘要。历史阶段文档中的 `E:\AI` 与本机测试目录仅是开发环境记录，不要求贡献者使用相同路径；不要提交 `bin/`、`obj/` 或 `pdb` 等构建产物。
- 性能报告必须说明测试素材、条件、口径和采样范围；不要用一次截图替代测量，也不要隐藏未达标或失败的测试。
- 真实多显示器、Windows 11、不同 DPI/GPU 必须由相应真机测试确认后才能标为已验证。

## 安全问题

请按 [SECURITY.md](SECURITY.md) 私下报告安全问题，不要先公开漏洞细节。
