# LiveWall

**把本地视频、图片和 GIF 变成桌面图标后方的动态壁纸。** 免费开源 · Windows 10/11 x64 · 简体中文 · GNU GPL v3.0

![LiveWall 壁纸库](docs/evidence/stage-4/library-official-final.png)

## 下载与安装

仓库位于 [zaqu-12/LiveWall](https://github.com/zaqu-12/LiveWall)。安装包、免安装便携版与 SHA-256 校验值位于 [Releases](https://github.com/zaqu-12/LiveWall/releases/latest)；官方静态目录、发布说明与在线图库由 [GitHub Pages](https://zaqu-12.github.io/LiveWall/) 提供。

- **安装版**：运行 `LiveWall-1.0.0-setup.exe`，当前用户安装，不需要管理员权限；默认目录为 `%LocalAppData%\Programs\LiveWall`。
- **便携版**：解压 ZIP，保留完整目录后运行 `LiveWall.exe`；不要遗漏 `libvlc`、`x64`、`OfficialFeed` 等目录。
- **卸载**：Windows“设置 → 应用”中卸载 LiveWall；默认保留 `%LocalAppData%\LiveWall` 中的素材库与设置，细见[安装说明](docs/18-stage-5-run-instructions.md)。

> 首版未购买代码签名证书，安装包、卸载程序和 `LiveWall.exe` 未签名，Windows 可能提示“未知发布者”。请从官方发布页下载并在运行前核对 SHA-256。

> 如果 `github.com` 访问缓慢或无法连接，可打开 [GitHub Pages 备用下载](https://zaqu-12.github.io/LiveWall/release.html#pages-downloads)：发布页由 Pages 直接托管安装版、便携 ZIP 与 `SHA256SUMS.txt`，无需先打开 GitHub Releases 页面。

## 主要功能

- **本地素材库**：导入 JPG、PNG、GIF、MP4、WebM 并复制到软件自己的素材库；SHA-256 去重、缩略图、分辨率/时长/帧率；搜索、类型/官方筛选、排序与详情。
- **桌面播放**：图片、GIF、静音循环视频显示在桌面图标后方；图片/GIF/视频适应、填充、拉伸；GIF/视频 0.25×—3.00×。
- **显示器管理**：每块显示器独立保存当前壁纸、播放列表、缩放、速度与轮换；适配、填充、拉伸可在显示器页即时切换。
- **自动轮换**：按分钟间隔与多个每日固定时刻；顺序或随机；每日触发重置间隔；手动暂停期间不轮换，继续后逾期只切换一次。
- **专注播放**：全屏应用出现时自动暂停（默认仅暂停受影响显示器，可切换全部暂停），退出全屏后恢复。
- **托盘与自启动**：关闭窗口继续托盘运行；托盘打开、暂停/继续、下一张、开机自启动开关、退出；再次启动唤回已有窗口；自动启动隐藏到托盘并恢复壁纸。
- **官方精选**：内置 3 个官方包/7 张素材；静态目录与包清单、HTTP/HTTPS/本地源、SHA-256 校验、安全解压、失败回滚、离线缓存、增量更新、来源与许可证显示。
- **在线图库**：相册式浏览 **119 张**开放许可壁纸（自然/宇宙 17 张、动漫/二次元 18 张、中国古风 4 张、科幻 20 张、机械 20 张、人物 20 张、风景 20 张）；每张图片独立按需下载，核对 SHA-256 后加入壁纸库，并可一键设为当前显示器的桌面壁纸；也可仅下载到壁纸库。图片不随安装包分发，安装包保持精简。
- **程序更新检查**：显示当前/最新版本与说明、发现新版本时提示并打开下载页；不静默安装。

![官方精选](docs/evidence/stage-4/featured-installed.png)

## 已知限制

- 当前真机验证环境为 **Windows 10 22H2 单屏 1920×1080**。Windows 11、多显示器、不同 DPI/GPU 尚未完成真机验证；自动规则测试不能替代硬件验证。首次发布按已验证范围提供支持。
- 首版未签名，没有发布者数字签名或证书固定；官方精选/更新完整性依赖 HTTPS、静态清单 SHA-256 与发布仓库权限。
- **在线图库需要网络**：图片与缩略图托管在官方 GitHub Pages，不随安装包分发；离线或仅使用内置离线目录时不加载在线图库，但已下载导入的壁纸仍可使用。当前图库为 119 张静态 JPG，不含动态 WebM。
- 官方包更新采用增量保留策略，不自动删除旧素材；程序更新只打开下载页，不自动下载/安装。
- 暂无账号、云同步、社区上传、官方内容后台、32 位或 ARM64 构建。
- 更多限制与验证边界见 [第 5 阶段验收与发布计划](docs/16-stage-5-acceptance.md) 和后续发布报告。

## 从源码构建

需要 Windows 10/11 x64、.NET Framework 4.8 与 .NET SDK 10（见 `global.json`）。从仓库根目录：

```powershell
dotnet restore src\LiveWall.App\LiveWall.App.csproj
dotnet build src\LiveWall.App\LiveWall.App.csproj -c Release --no-restore
```

测试、生成官方目录内容、运行发布构建脚本的完整说明见 [CONTRIBUTING.md](CONTRIBUTING.md)。仓库包含固定的 `tests/fixtures`、可移植的测试工程和 CC0/CC BY 来源清晰的素材说明；不需要维护者本机个人目录。

## 许可证与合规

- LiveWall 主体源代码采用 **GNU GPL v3.0**，全文见 [LICENSE](LICENSE)。
- 第三方运行时许可证文本见 [licenses/](licenses/README.md)，组件与素材来源、署名与修改说明见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
- 官方原创壁纸为 CC0 1.0；官方与示例中的 Big Buck Bunny 片段为 © 2008 Blender Foundation，CC BY 3.0；4:3 MP4 测试片段为 mp4.to 免费测试样本（注明来源，不声称为原创）。
- 官方精选与程序更新不要求账号，不上传用户素材，不运行自建后端；初始使用随程序提供的离线目录，联网后使用官方静态源并在无法联网时回退。

## 文档

- [1.0.0 发布说明](docs/17-release-notes-1.0.0.md)
- [安装、升级、卸载与验收说明](docs/18-stage-5-run-instructions.md)
- [在线图库与按需下载](docs/21-online-gallery.md)
- [维护交接与续接指南](docs/22-maintenance-handoff.md)
- [第 5 阶段验收与发布计划](docs/16-stage-5-acceptance.md)
- [需求基线](docs/01-requirements-baseline.md) · [全流程路线图](docs/02-roadmap.md)
- 历史阶段：[需求与第 1 阶段](docs/04-stage-1-report.md) · [第 2 阶段报告](docs/08-stage-2-report.md) · [第 3 阶段报告](docs/11-stage-3-report.md) · [第 4 阶段报告](docs/14-stage-4-report.md)
- [贡献指南](CONTRIBUTING.md) · [安全说明](SECURITY.md)

## 项目状态

- 第 1–4 阶段均已通过用户验收（2027-01-01）：原型、素材库与界面、可日用核心闭环、官方精选与更新。
- 第 5 阶段“打磨、补测与发布”的公开发布已完成（2027-01-01）：**v1.0.0** 安装包/便携版已发布到 [GitHub Releases](https://github.com/zaqu-12/LiveWall/releases/tag/v1.0.0)，GPL-3.0 源码、许可证与在线图库素材已公开在 [公开仓库](https://github.com/zaqu-12/LiveWall)，官方源与在线图库已部署到 [GitHub Pages](https://zaqu-12.github.io/LiveWall/)。等待用户最终验收。
- 产品正式名称为 **LiveWall**。开发历史、逐项验收结果和证据保存在 `docs/` 与 `docs/evidence/`。

## 测试环境

Windows 10 专业版 22H2（Build 19045.6456）· Intel Core i3-12100 · Intel UHD Graphics 730 · 单屏 1920×1080 · .NET Framework 4.8。Windows 11、多显示器及其他显卡需后续真机补测。
