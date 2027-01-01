# 第 5 阶段证据索引

本目录保存 LiveWall 1.0.0 的开发者验证证据：自动回归、官方源/离线回退、2 小时视频长跑、安装/升级/卸载、在线图库按需下载与相册界面测试、静态发布目录哈希和发布包校验值。截图与日志来自本机测试实例，不属于正式官方内容或公开发行物。

## 1. 文件清单

| 文件 | 内容 |
|---|---|
| `stage4-harness-1.0.0.txt` | Stage 4 规则、下载、校验、缓存、更新、回滚与内置官方目录：**87 项通过、0 项失败** |
| `stage3-regression-harness.txt` | Stage 3 回归：**64 项通过、0 项失败** |
| `stage2-regression-harness.txt` | Stage 2 回归（仓库夹具）：**68 项通过、0 项失败** |
| `gallery-harness.txt` | 在线图库回归：17 项清单/图片/缩略图/许可署名、非法输入拒绝、按需下载导入、重复复用、SHA-256 篡改拒绝：**19 项通过、0 项失败** |
| `gallery-harness-119.txt` | 扩充后图库回归（119 项清单/图片/缩略图/许可署名、非法输入拒绝、按需下载导入、重复复用、SHA-256 篡改拒绝）：**19 项通过、0 项失败** |
| `online-gallery-ui-session.txt` | 最终 CD3B 测试副本的相册式在线图库界面实测日志（33 行，含两次下载/导入、一次设为桌面、正常退出）：**0 ERROR、0 WARN**。测试用本地回环 Pages 站点和独立测试数据 |
| `public-pages-gallery-ui-session.txt` | 最终安装版 CD3B 使用**正式公网 Pages 默认源**的界面实测日志（31 行）：官方精选显示在线源/3 包/1.0.0；在线图库加载 17 张卡片，下载 1,990,661 字节图片并设为桌面；**0 ERROR、0 WARN**、正常退出码 0 |
| `public-pages-verification.txt` | 公网 GitHub Pages 核验：首页/发布页、GPL 许可证、官方 feed（3 包/7 项）与包/封面哈希、`gallery.json`（17 项）、17 张图片大小/SHA-256 与 17 张缩略图、公开 CREDITS；**TOTAL failures: 0** |
| `public-release-asset-download.txt` | 公开 GitHub Release 三个资产的 Range 分块完整下载与逐文件 SHA-256 核对日志（安装包 39 块、便携 ZIP 65 块、校验清单 1 块） |
| `public-release-verification.txt` | 公开仓库/Release 元数据、GPL-3.0、公开内容核对、标签指向与下载资产哈希核验；结果见文件末尾 |
| `public-pages-mirror-verification.txt` | GitHub Pages 备用下载验证：Actions 运行 `53125512645` 的镜像下载/校验步骤成功；首页与发布页含备用下载区块与三条直链；从公网 Pages 完整下载安装包、便携 ZIP 与校验清单并核对 SHA-256 与 Release 一致；**TOTAL failures: 0** |
| `public-pages-gallery-expansion.txt` | 扩充后公网验证：Actions 运行 `53131293604` 成功；公网 `gallery.json` 119 项、分类计数符合计划；119 张图片全部下载并逐一匹配 SHA-256（119/119）；119 张缩略图 HTTP 200；公开完整署名文件可访问；**TOTAL failures: 0** |
| `ui-feed-source-session.txt` | 上一候选 FF7B 的默认在线源测试会话：回环测试 feed 读取与停止服务后的内置目录回退；回退时的 1 条 WARN 是预期行为，测试 feed 不是正式源 |
| `ui-final-observation.txt` | 长跑结束后的 FF7B 界面核对记录（UI Automation 读取；非截图） |
| `release-site-integrity.txt` | 最终本地 `release-site/` 核对：官方 feed（3 包/7 项/包内文件/封面）、在线图库（17 项图片大小与 SHA-256、缩略图存在）、必需文件；**TOTAL failures: 0**，共 51 个文件（部署时工作流另加 `downloads/` 下 3 个镜像文件） |
| `final-candidate-package-sha256.txt` | 最终候选包：安装包、便携 ZIP、校验清单、exe/Core 的字节数、SHA-256、版本与签名状态 |
| `longrun-summary.txt` / `longrun-samples.csv` | FF7B 构建的单屏 1080p 官方视频托盘隐藏 2 小时长跑：**232 个样本**、实际 7,222.8 秒（120.4 分钟）、30 秒设定间隔 |
| `app-longrun-session.txt` | FF7B 长跑应用完整日志（含结束后的界面查看与正常退出）：**1,480 行、0 ERROR、0 WARN**，退出码 0，恢复原 Windows 壁纸 |
| `online-gallery-installer-tests.txt` | 最终 CD3B 安装包的隔离安装/启动/卸载与默认安装升级摘要（安装包体积、exe/Core 哈希、0 张图库图片、数据保持） |
| `online-gallery-installer-install.txt` | 最终包隔离目录安装日志 |
| `online-gallery-installer-uninstall.txt` | 最终包隔离目录卸载日志（含自启动清理） |
| `online-gallery-installer-session.txt` | 最终包隔离安装后启动日志（7 张壁纸/1080p 视频恢复，0 ERROR/0 WARN） |
| `online-gallery-upgrade-default.txt` | 最终包覆盖升级本机默认安装目录的日志 |
| `installer-tests.txt` | 早先候选（D691→FF7B）的安装/覆盖升级/重装/卸载/便携验证摘要与数据保留哈希对照 |
| `installer-old-candidate-install.txt` | 早先候选 D691 安装日志 |
| `installer-upgrade-install.txt` | FF7B 覆盖安装日志 |
| `installer-reinstall.txt` | FF7B 再覆盖安装日志（不启动应用，精确核对用户数据哈希不变） |
| `installer-uninstall.txt` | FF7B 卸载日志 |
| `installed-old-candidate-session.txt` / `installed-final-session.txt` | 早先候选与 FF7B 安装后的启动日志（7 张壁纸/1080p 视频恢复） |
| `portable-final-session.txt` | 上一候选便携 ZIP 解压后独立启动日志（0 ERROR/0 WARN） |

## 2. 最终界面核对与截图说明

- FF7B 构建：长跑结束后通过 UI Automation 确认壁纸库（`大雄兔·1080p` 正在播放、来源“官方精选 · 开源动画：大雄兔”）、官方精选（3 个包、“已是最新”、当前/目录最新均为 1.0.0）与设置页（`版本 1.0.0 · 首个正式版`、新复选框、退出按钮）。详见 `ui-final-observation.txt`。
- CD3B 最终构建（含在线图库）：在隔离测试副本 `Stage4Test` 中通过 UI Automation 确认“在线图库”页面显示 **17 张卡片**、17 个“下载并设为桌面”和 17 个“仅下载到壁纸库”按钮；本地回环 Pages 服务器收到 17 张缩略图与 2 张完整图片的 HTTP 200 请求。点击 `GallerySet_nature-wilderness` 后日志显示图片下载校验、导入“苍翠荒野”、图片壁纸开始播放，卡片变为“设为桌面/已在壁纸库”；点击 `GalleryDownload_cosmos-earth-daylight` 只下载并导入“地球边缘的日光”。测试库 2 项、Library/Thumbnails/GalleryCache 各 2 文件；应用日志 **0 ERROR/0 WARN**，通过设置页正常退出并恢复原 Windows 壁纸。
- CD3B 最终安装版正式公网验证（2027-01-01 18:07–18:08）：隔离副本使用默认 `https://zaqu-12.github.io/LiveWall/feed.json`，独立测试数据。UI Automation 确认“官方精选”显示“LiveWall 官方在线源”、3 个官方包、当前/目录最新 1.0.0；“在线图库”从正式公网 `https://zaqu-12.github.io/LiveWall/gallery.json` 加载 17 张卡片与 17 组按钮。点击 `GallerySet_nature-wilderness`：日志记录下载校验 1,990,661 字节、导入“苍翠荒野”、图片壁纸开始播放；界面状态“已设为当前显示器的桌面壁纸”。测试库 1 项、Library/Thumbnails/GalleryCache 各 1 个文件；应用日志 31 行、**0 ERROR/0 WARN**，正常退出码 0 并恢复原壁纸。详见 `public-pages-gallery-ui-session.txt`。
- 截图限制：CUA 窗口截图对 LiveWall 与 GitHub Desktop 持续返回 `WINDOW_CHANGED`，因此没有新的 1.0.0 截图；界面验证以 UI Automation 记录、应用日志与已有的第 4 阶段截图为证，未绕过工具限制。

## 3. 自动测试与构建

最终构建上的回归：Stage 4 **87 项**、Stage 3 **64 项**、Stage 2 **68 项**、在线图库 **19 项**，失败数均为 0。最终应用 Release 构建 0 警告、0 错误；测试工程只有 NuGet 漏洞审计源不可达的 `NU1900` 警告，不是代码或测试失败。

仓库可复现性检查：从本地仓库全新克隆最终提交 `b4917513384a2da50f9ae86ebf1f1e8e24e46303` 到 `logs/stage5/clean-clone-check`，使用隔离 NuGet 缓存按文档还原/重建。应用 Release 构建 0 警告/0 错误；克隆内重建 Pages（17 图片/17 缩略图）后，Stage 4/3/2 与在线图库回归分别以 **87/64/68/19 项**全部通过。完整日志见 `clean-clone-check.txt`；克隆可执行文件哈希因提交/构建元数据与发布包不同，发布资产以单独验证的打包产物为准。测试媒体来自仓库 `tests/fixtures`，脚本不依赖维护者个人目录。

公开发布验证（2027-01-01）：公开仓库 `https://github.com/zaqu-12/LiveWall` 的发布提交为 `e846ace6449ebc9e1b49f2775ff779351889930e`（`v1.0.0` 标签指向该提交）；GitHub Pages 工作流运行 `53119411350` 成功；公网 Pages 与 Release 三个资产逐项核对结果分别见 `public-pages-verification.txt`、`public-release-verification.txt`、`public-release-asset-download.txt`。随后针对 `github.com` 访问不稳定，在提交 `985236b811e9b12248730b64bc788f2075b12e0c` 为发布页增加了 GitHub Pages 直接下载镜像；Actions 运行 `53125512645` 全部步骤成功，公网镜像完整下载与 SHA-256 核对见 `public-pages-mirror-verification.txt`。在线图库随后扩充至 **119 项**（commit `fde3f50e060ec4019e35e5aaa551b47b3d116181`），Actions 运行 `53131293604` 成功；119 张图片逐一公网下载匹配 SHA-256、119 张缩略图可访问，见 `public-pages-gallery-expansion.txt`，本地扩充回归见 `gallery-harness-119.txt`。

## 4. 长跑与内存（构建 FF7B）

- 构建：`LiveWall.exe` SHA-256 `FF7B3D8CC375B3C9A09E267C157793CB6E5F9D148241351B2266009B07E7B87A`（不含后加的在线图库页面）；最终构建为 `CD3B180B…`。
- 条件：Windows 10 22H2 单屏 1920×1080、i3-12100/UHD 730；独立测试数据（7 张官方壁纸、当前官方 1080p 视频）；主窗口隐藏到托盘，期间不操作界面。
- 时长：2027-01-01 13:15:15—15:15:39（采样实际 7,222.8 秒），30 秒设定间隔，共 232 个样本。
- 结果：整机 CPU 平均 **0.642%**、峰值 1.359%；工作集平均 **101.5 MB**（最大 114.5 MB，结束 95.0 MB）；专用字节平均 **525.3 MB**（最大 529.9 MB，首样本 523.5 MB、末样本 523.1 MB，最小 498.0 MB）；GPU 视频解码平均 10.5%、峰值 19.3%。专用字节线性趋势约 +0.00022 MB/样本（约 +0.027 MB/小时），无持续增长。
- 稳定性：1 次 GPU 计数器查询失败，记录在摘要中，不用插值补造；应用日志 0 ERROR/WARN，无崩溃，正常退出码 0 并恢复原 Windows 壁纸。
- **最终 CD3B 构建未重新执行 2 小时长跑**；其新增代码位于在线图库页面/下载导入路径，已通过 87/64/68/19 项回归、17 张图库界面实测与最终包安装/启动/卸载验证。不要将 FF7B 长跑描述为 CD3B 的 2 小时结果。

## 5. 安装、升级、卸载与便携运行

详细逐项结果见 `installer-tests.txt`（早先候选）与 `online-gallery-installer-tests.txt`（最终 CD3B 包）。

- **最终安装包**：40,579,434 字节（约 40.6 MB；仅比上个候选多 5,578 字节），未签名；便携 ZIP 67,272,244 字节。安装目录 458 个文件、OfficialFeed 9 个文件、**0 张在线图库图片**；README 与发布页包含在线图库说明。
- **最终包隔离安装/启动/卸载**：安装 exit 0，启动独立数据恢复 7 张壁纸/1080p 视频，0 ERROR/0 WARN；模拟 HKCU Run 后卸载 exit 0，隔离安装目录、开始菜单快捷方式、卸载注册项与自启动值均移除；真实默认用户数据哈希与 Library/Thumbnails（21/21）不变。
- **本机默认安装升级**：旧候选→最终 CD3B 覆盖安装 exit 0；exe/Core 为最终哈希、458 文件、OfficialFeed 9、0 张图库图；真实 `settings.json`/`library.db` 哈希不变，Library 仍为 21 项。
- **早先候选**（`installer-tests.txt`）：D691 安装与启动、D691→FF7B 覆盖升级、FF7B 重装（哈希不变）、FF7B 卸载（快捷方式、自启动与卸载项清理，数据保留）、便携 ZIP 启动均通过。
- 在线图库 17 张图（约 54.7 MB）只进入 Pages 站点，不进入安装包/便携 ZIP；安装包保持精简。

## 6. 证据边界

- 没有真实 Windows 11、第二台显示器、物理热插拔或真实休眠/唤醒测试；也没有从更早公开发行版本升级的测试（1.0.0 是首个公开发行版本，覆盖升级用之前候选验证）。
- 在线图库已用最终安装版对正式公网 Pages 完成加载/下载/校验/入库/设为桌面实测（独立测试数据）；测试前也完成了本地回环界面测试（含“仅下载到壁纸库”路径）。最终 CD3B 的公网实测未再次覆盖断网/仅内置离线目录切换；该回退测试记录于早先 FF7B 候选的 `ui-feed-source-session.txt`，不将其表述为 CD3B 的复测结果。
- 长跑范围、截图限制和在线图库（需网络、无离线缩略图、仅 17 张静态图、不含动态 WebM）限制见第 4 节与报告第 12 节。
- 本目录中的历史候选证据不替代最终 CD3B 构建的最终包测试；两者均已保留以显示变更与验证过程。
