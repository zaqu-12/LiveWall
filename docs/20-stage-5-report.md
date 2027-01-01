# 第 5 阶段验收与发布报告：LiveWall 1.0.0

- 日期：2027-01-01
- 开发验证状态：**完成**（安装包/便携包、许可材料、自动回归、2 小时长跑、在线图库实现与实测、安装/卸载验证、静态站点生成见第 2–8、10–12 节）
- 公开部署状态：**已完成**（2027-01-01 已公开推送 GPL-3.0 源码、启用 GitHub Pages 并发布 v1.0.0 Release；公网实测见第 9 节）
- 用户最终验收：**待用户确认**（S5-12；最终发布验收口径见第 13 节）
- 验收标准与发布计划：[第 5 阶段验收标准](16-stage-5-acceptance.md)
- 证据与日志索引：[第 5 阶段证据](evidence/stage-5/README.md)
- 在线图库实现说明：[在线图库与按需下载](21-online-gallery.md)

## 1. 阶段目标与结果摘要

第 5 阶段把已通过验收的 LiveWall 0.4.0 推进到首个正式发布候选 **1.0.0**。本阶段完成：

1. 统一正式名称与版本为 **LiveWall 1.0.0**，包括程序集/文件版本、清单、界面、设置页、官方静态目录与页面、发布说明。
2. 交付 **GPL-3.0** 主许可证、LGPL-2.1/LGPL-2.0 第三方许可证文本、第三方组件与素材声明、贡献指南、安全说明和可复现的仓库测试夹具。
3. 用 **Inno Setup 6.7.4** 制作当前用户范围、无需管理员的未签名安装包与卸载程序，同时生成免安装便携 ZIP。
4. 完成安装、覆盖升级、重装、卸载、自启动清理、数据保留与便携运行的验证。
5. 完成单屏 Windows 10 上 **2 小时** 1080p 官方视频托盘隐藏长跑：232 个样本、无崩溃、日志 0 ERROR/0 WARN、无持续内存增长（长跑构建为 FF7B；最终 CD3B 构建的范围披露见第 7 节）。
6. 完成第 2/3/4 阶段回归 **68/64/87 项**以及新增在线图库回归 **19 项**，全部通过；最终应用 Release 构建 0 警告、0 错误。
7. 构建并部署 GitHub Pages 静态站点：发布页、官方 feed（3 个官方包/7 项）、在线图库 `gallery.json` 与 **17 张开放许可静态壁纸**（`nature/` 10 张、`cosmos/` 7 张）及缩略图、许可文件与发布说明。
8. 增加官方源配置：默认读取 `https://zaqu-12.github.io/LiveWall/feed.json`，网络不可用时自动回退内置离线目录；设置页提供“仅使用内置离线目录”与自定义静态源。
9. 根据用户追加要求，新增应用内**相册式“在线图库”**：从官方 Pages 逐张按需下载、SHA-256 校验、导入壁纸库并可直接设为当前显示器桌面；**17 张图库图片不进入安装包**，安装包保持约 40.6 MB。
10. 完成公开发布：用户授权后，将 GPL-3.0 源码、许可证、测试、文档与图库素材推送到公开仓库；GitHub Pages 部署成功；`v1.0.0` Release 正式发布并上传安装包、便携 ZIP 与 `SHA256SUMS.txt`；用最终安装版从正式 Pages 实测在线图库下载并设为桌面成功。针对部分网络访问 `github.com` 困难，又为发布页增加了由 GitHub Pages 直接提供安装包/便携 ZIP/校验清单的备用直链。
11. 开发者完成最终发布验证；当前仅剩用户最终验收（S5-12）。

## 2. 用户决定与验证环境

| 项目 | 已确认决定 |
|---|---|
| 正式名称 | **LiveWall** |
| 首发版本 | **1.0.0** |
| 主程序许可证 | **GPL-3.0**；首次公开正式发布时同步公开源码 |
| 发布托管 | GitHub 公开仓库 + GitHub Releases/Pages，无自建后端与账号系统 |
| GitHub 仓库 | `zaqu-12/LiveWall`（用户创建并改为正确大小写） |
| Windows 11 / 多显示器 | 当前无真机测试者；首次发布按已验证的单屏 Windows 10 范围发布，并明确标注未验证 |
| 代码签名 | 零预算不购买证书；首版程序、安装包、卸载程序未签名，公布 SHA-256 与已知限制 |
| 安装包工具 | 用户允许安装 Inno Setup 6.7.4 |
| 在线图库与精简安装包（追加） | 用户要求“下载软件的人能从库中挑选图片，下载后安装到桌面；安装软件尽可能小”；确认采用应用内相册式在线图库、图片托管于官方 Pages 按需下载、仅包含 17 张静态图（不含 70 MB 动态 WebM） |
| 公网发布授权（2027-01-01 后续确认） | 用户明确授权现在公开部署 GitHub Pages 与 v1.0.0 Release，并同步公开 GPL-3.0 源码 |

验证环境：Windows 10 专业版 22H2（Build 19045.6456），Intel Core i3-12100 / Intel UHD Graphics 730，单屏 1920×1080，8 个逻辑处理器，.NET Framework 4.8；构建使用 .NET SDK 10.0.405。测试实例为普通用户（Medium）副本，未以管理员运行。

## 3. 许可证、来源与开源仓库材料

- 根目录 `LICENSE` 为 GNU GPL v3.0 完整文本；`licenses/LGPL-2.1.txt`、`licenses/LGPL-2.0.txt` 与 `licenses/README.md` 对应 LibVLCSharp、libVLC 等第三方组件；`THIRD-PARTY-NOTICES.md` 说明运行时组件、官方壁纸包、测试素材与在线图库素材的来源、署名、许可证与未修改二进制情况。
- 新增 **在线图库素材**来源清单：`release-assets/OpenGallery/CREDITS.md`（逐项作者、许可证、来源页、处理方式与 SHA-256）与 `catalog.json`（生成源）。10 张来自 Wikimedia Commons（9 张 CC0 1.0、1 张 Public Domain），6 张 NASA/JSC 图像为公有领域，1 张韦布“宇宙悬崖”保留 NASA, ESA, CSA, STScI 署名；不包含动态 WebM。
- 新增 `CONTRIBUTING.md` 与 `SECURITY.md`；测试夹具放入 `tests/fixtures/stage2`；测试工程、生成脚本、性能测量与图库生成脚本均使用仓库相对路径，不再依赖维护者个人目录。`scripts/build-release.ps1` 的 Inno Setup 查找路径已去除维护者用户名。
- `README.md`、`docs/21-online-gallery.md`、升级后的安装版 README/README 与发布页说明如何安装、使用在线图库、构建、测试、许可证与已知限制。
- 未将 GitHub 密码、令牌、验证码或密钥写入仓库、脚本、日志或安装包。历史测试证据中的 `E:\AI` 与测试用户目录仅是开发测试环境记录，不构成运行要求。

## 4. 1.0.0 产品与版本变更

- 程序集/文件版本、`app.manifest`、侧栏、设置页“版本 1.0.0 · 首个正式版”、User-Agent、官方 `feed.json` 与发布说明统一为 1.0.0。
- `Official/OfficialFeedConfiguration.cs` 从程序目录 `OfficialFeed/official-source.txt` 读取默认静态 feed URL；正式候选为 `https://zaqu-12.github.io/LiveWall/feed.json`。`FeaturedView` 的源顺序：仅内置离线 → 使用内置目录；自定义 URL → 自定义源；否则官方默认源；失败时回退内置目录并显示警告。
- 设置页新增“仅使用内置离线目录（不联网检查更新）”复选框、恢复官方默认按钮与状态说明；保留浅色/深色/跟随系统主题和原有 AutomationId。
- **在线图库（追加功能）**：
  - 新增 Core 命名空间 `LiveWall.Core.Gallery`：`OnlineGalleryModels`、`OnlineGalleryValidator`（schema、ID、标题/说明/许可/来源/作者长度、图片协议与同源、大小上限 25 MB、尺寸、SHA-256、JPG/PNG 扩展名、重复 ID 等校验）、`OnlineGalleryService`（读取清单、按需下载到 `GalleryCache`、核对大小与 SHA-256、复用现有官方导入/回滚逻辑导入壁纸库、按 SHA-256 去重）。
  - 新增 WPF `Views/GalleryView.xaml(.cs)`、`GalleryCard`、`Converters/ImageUrlConverter`；侧栏新增“在线图库”（`NavGallery`，Tag `Gallery`），`MainWindow` 接入 `GalleryPage` 与页面切换。
  - 相册式卡片网格展示缩略图、标题、说明、尺寸/大小/许可、来源/作者；每张卡片有“下载并设为桌面”和“仅下载到壁纸库”。下载进度、状态与错误在卡片内显示；当前显示器不可用或无显示器时给出明确提示。
  - 在线图库清单地址从生效的官方 feed 地址派生（同一目录下的 `gallery.json`）；默认官方源时为 `https://zaqu-12.github.io/LiveWall/gallery.json`。在设置中只使用内置离线目录，或没有配置在线源时，页面明确显示不可用；已导入素材库的壁纸不受影响。
  - 在线图库图片只在用户点击下载/设为桌面时获取；缩略图仅作展示；真正入库的完整图片始终先核对大小与 SHA-256。成功导入后来源为“官方精选 · 在线图库”。
  - 已修复界面验收中发现的两个问题：`ProgressBar.Value` 改为 OneWay 绑定（否则加载卡片时绑定只读属性异常）；图库下载完成后在调用线程上下文执行导入，避免在后台线程触发壁纸库 UI 事件。
- 长跑结束后界面核对（上一候选 FF7B）：壁纸库、官方精选（3 个包、当前/目录最新 1.0.0）与设置页新控件正常；详见 `docs/evidence/stage-5/ui-final-observation.txt`。最终 CD3B 构建的图库 UI 实测见第 5.2 节与 `online-gallery-ui-session.txt`。
- `release.html`/`index.html` 更新为 1.0.0 发布说明，新增在线图库内容、安装包精简说明与开放图库许可提示；在 Pages 主机上自动显示真实仓库/Release 按钮。

## 5. 构建与自动回归

### 5.1 应用构建

- 最终可执行文件 `LiveWall.exe`：**351,232 字节**，SHA-256 `CD3B180B084A7A38A19AEC48177B162AEEE66B01CBB3B1E60105A7019D2A1FB3`，FileVersion `1.0.0.0`。
- `LiveWall.Core.dll`：**123,392 字节**，SHA-256 `E6A487F599D74A57EE34B06CBAEB0A7900183DA031D1DCD93B07AC1F17ABA97D`。
- 最终应用 Release 构建 **0 警告、0 错误**。官方 feed 的生成时间/版本说明在之后更新，exe/Core 未再重新编译；最终打包使用同一构建输出。
- 嵌入的官方 `feed.json`：5,023 字节，SHA-256 `B72117EAF5ED4FA6D1ADE13E489BE16B675F4C61F1A55B7CF986CA4700BF15D5`；仍为 3 个官方包/7 项，包 ZIP 哈希保持不变（见第 8 节）。

### 5.2 自动回归与界面验收

| 测试 | 结果 |
|---|---:|
| Stage 4 规则、下载、校验、缓存、更新、回滚与内置官方目录 | **87 项通过、0 项失败** |
| Stage 3 回归 | **64 项通过、0 项失败** |
| Stage 2 回归（仓库夹具） | **68 项通过、0 项失败** |
| 在线图库回归（清单/哈希/许可、非法输入、下载导入、重复复用、篡改拒绝） | **19 项通过、0 项失败** |
| 相册式在线图库界面实测 | **通过**（见下） |

- 最终回归输出在 `docs/evidence/stage-5/`：`stage4-harness-1.0.0.txt`、`stage3-regression-harness.txt`、`stage2-regression-harness.txt`、`gallery-harness.txt`。测试工程构建仅有 NuGet 审计源不可达的 `NU1900` 警告；最终应用 Release 构建 0 警告/0 错误。
- **在线图库界面实测**（隔离测试副本 `Stage4Test`，新构建 `CD3B…`，独立测试数据，本地回环 Pages 站点）：
  - 打开“在线图库”显示 17 张卡片；页面状态为“在线图库 · 开放许可壁纸”“共 17 张图片”；UIA 树包含 17 个 `GallerySet_*` 与 17 个 `GalleryDownload_*` 按钮。回环服务器记录 17 张缩略图与 2 张完整图片的 HTTP 200 请求。
  - 点击 `GallerySet_nature-wilderness`：“下载中/已设为当前显示器的桌面壁纸”；应用日志记录图片下载校验（1,990,661 字节）、导入“苍翠荒野”、图片壁纸开始播放；卡片变为“设为桌面/已在壁纸库”。
  - 点击 `GalleryDownload_cosmos-earth-daylight`：仅下载并导入“地球边缘的日光”，不切换桌面；卡片显示“已下载并加入壁纸库。可在壁纸库中选择‘设为壁纸’。”
  - 测试库最终 2 项，来源均为“官方精选 · 在线图库”，Library/Thumbnails/GalleryCache 各 2 个文件；应用日志 0 ERROR、0 WARN，会话正常退出码 0。证据：`online-gallery-ui-session.txt`。
  - 通过设置页“退出 LiveWall”正常退出，恢复原 Windows 壁纸；已清理 `Stage4Test` 与测试数据。
- 本地生成并校验的 Pages 站点包含 `gallery.json`（17 项、9,495 字节）、17 张缩略图、17 张完整图片；图库回归逐项核对图片大小与 SHA-256、缩略图存在、相对同源 URL、CC0/公有领域/Webb 署名，并验证拒绝非法 schema、非法哈希、重复 ID、远程目录指向本机/跨站 URL、下载后哈希不匹配。

### 5.3 全新克隆复现性

- 对最终代码提交 `b4917513384a2da50f9ae86ebf1f1e8e24e46303` 执行了全新克隆检查（克隆到忽略目录 `logs/stage5/clean-clone-check`，使用隔离 NuGet 缓存）：应用与四个测试工程全部还原/构建成功，应用 Release 构建 **0 警告、0 错误**。
- 在克隆中用 `scripts/build-pages.ps1` 重建 Pages 站点（17 张图片、17 张缩略图），随后 Stage 4 **87 项**、Stage 3 **64 项**、Stage 2 **68 项**、在线图库 **19 项**全部通过，克隆工作树在测试后保持干净；完整日志：`docs/evidence/stage-5/clean-clone-check.txt`。
- 克隆构建的 `LiveWall.exe` SHA-256 为 `0C3940FAAC4C048FAB5870D4D4F280E91009E91D8A54DE7974FA66169B40C1DE`，与发布包的 `CD3B180B…` 不同——本地项目的提交/构建元数据会影响二进制；发布资产始终使用经过安装、界面和回归验证的打包产物。

## 6. 安装包、便携版、覆盖升级与卸载

### 6.1 最终包内容与策略

- 最终安装包 `LiveWall-1.0.0-setup.exe`：**40,579,434 字节**（约 40.6 MB；较上一版仅 +5,578 字节），SHA-256 `a92d1e27cad1feaf0bfabbeefe9e4562176bc8fee7fa902f4a032a12499a84fe`，**NotSigned**。
- 便携 ZIP `LiveWall-1.0.0-win64.zip`：**67,272,244 字节**，SHA-256 `fdf63e505ec718ab0e1f794fc0257d506941fa813c54a5c34f1d70e4e5c20c06`。
- 便携目录 **456 个文件**：应用与 x64 运行库、`libvlc\win-x64`、`OfficialFeed` 9 个文件（3 个内置官方包 + 封面/feed/release/源地址）、`Samples` 7 个样例、`licenses` 3 个文件、README、LICENSE、第三方声明与发布说明；无 `.pdb`、x86/ARM64 运行库、测试工程、测试数据或日志。
- **在线图库 17 张图片、缩略图与 `gallery.json` 均不在安装包或便携 ZIP 中**（安装后目录内检查为 0）；它们只进入 Pages 站点。
- Inno Setup 6.7.4，`PrivilegesRequired=lowest`、x64 操作系统、默认目录 `%LocalAppData%\Programs\LiveWall`；创建开始菜单快捷方式，桌面快捷方式为可选任务（默认不勾选）；检查 .NET Framework 4.8 并拒绝在 LiveWall 运行时安装/卸载；不默认开启开机自启动。
- 卸载仅移除去向被卸载安装路径的 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\LiveWall` 值，不删除用户数据目录。

### 6.2 实测结果

详细早期安装/卸载/重装/便携验证见 `docs/evidence/stage-5/installer-tests.txt`；最终带在线图库构建的隔离安装/卸载验证见随后更新的 `online-gallery-installer-tests.txt`（日志在最终安装包测试目录，报告汇总如下）：

1. **最终包隔离安装**：安装到独立当前用户目录成功（exit 0），458 个文件、OfficialFeed 9 个文件、安装目录内 0 张图库图片；安装 exe SHA-256 `CD3B…`、Core `E6A4…`；FileVersion 1.0.0.0；开始菜单快捷方式存在、单个卸载项（版本 1.0.0）；README 与 release 页面包含“在线图库”说明。测试使用 `/DIR` 隔离目录，未触碰真实用户库。
2. **最终包隔离启动**：用独立测试数据（7 张官方壁纸、1080p 视频）从隔离安装目录启动，`Library initialized. Wallpapers: 7`、视频恢复播放、0 ERROR/0 WARN；随后强制结束并恢复原 Windows 壁纸。
3. **最终包隔离卸载**：模拟 `HKCU Run\LiveWall` 指向该隔离安装 exe 后静默卸载成功；隔离安装目录、开始菜单快捷方式、卸载注册项和 HKCU 自启动值全部移除；真实默认用户数据 `settings.json`/`library.db` 哈希和 Library/Thumbnails（21 项）不变；隔离测试数据保留。
4. **本机默认安装升级**：将最终包覆盖安装到默认目录（旧候选→最终 CD3B）成功（exit 0）；安装 exe/Core 为最终哈希、458 个文件、OfficialFeed 9 个文件、0 张图库图片；开始菜单快捷方式和卸载项正确；真实用户 `settings.json`/`library.db` 哈希不变，Library 仍为 **21 项**（其中 18 项由先前的本地开放图库导入）。
5. **早先候选的历史验证**（`installer-tests.txt`）：前一候选 D691 安装/启动/覆盖升级到 FF7B/重装/卸载/自启动清理/数据保持和便携 ZIP 启动均通过；升级范围仍为首版发布前候选间覆盖安装，不能声称为“从更早公开发行版升级”。

**安装包体积说明**：最终安装包 40.58 MB，只比上一版增加约 5.6 KB 的代码/文档变化；在线图库 17 张源图片合计约 54.7 MB，全部不随安装包分发。安装包的主要体积来自视频运行库与 3 个内置官方包，满足“尽可能小”的追加要求。

## 7. 2 小时长跑与可靠性

### 7.1 条件与结果（长跑构建 FF7B）

- 长跑构建 `LiveWall.exe` SHA-256 `FF7B3D8CC375B3C9A09E267C157793CB6E5F9D148241351B2266009B07E7B87A`（不含后加的在线图库页面）；最终发布构建为 `CD3B180B…`。
- 测试媒体/状态：大雄兔 1920×1080 H.264 MP4，10 秒循环；7 张官方壁纸在库中；自动轮换关闭；主窗口关闭到托盘后隐藏播放。
- 采样：PID 22260，2027-01-01 13:15:15—15:15:39；请求 7,200 秒、30 秒设定间隔；共 232 个样本，实际采样跨度 7,222.8 秒（120.4 分钟）。

| 指标 | 长跑结果 | 目标/说明 |
|---|---:|---|
| 整机 CPU 平均 / 峰值（Task Manager 口径） | **0.642% / 1.359%** | 平均 ≤5%，通过 |
| 单逻辑核心等效 CPU 平均 | 5.135% | — |
| 工作集：开始 / 最小 / 最大 / 平均 / 结束 | 92.6 / 70.9 / 114.5 / **101.5 MB** / 95.0 MB | 平均 ≤550 MB，通过（隐藏后主动裁剪未使用页） |
| 专用字节：首样本 / 最小 / 平均 / 最大 / 末样本 | 523.5 / 498.0 / **525.3 MB** / 529.9 / 523.1 MB | 平均/最大 ≤550 MB，通过 |
| 专用字节线性趋势 | +0.00022 MB/样本（约 +0.027 MB/小时） | 无持续增长 |
| GPU 视频解码平均 / 峰值 | 10.5% / 19.3% | — |
| GPU 3D 平均 / 峰值 | 7.9% / 10.2% | — |
| GPU 计数器查询失败 | **1 次**（232 个样本中 231 个含 GPU 数据） | 原样记录，未插值 |
| 应用日志 | 1,480 行，**0 ERROR、0 WARN**；无崩溃 | 长跑构建正常退出码 0，恢复原 Windows 壁纸 |

完整 CSV、摘要与日志见 `longrun-samples.csv`、`longrun-summary.txt`、`app-longrun-session.txt`。口径披露：工作集是关闭到托盘后主动裁剪未使用页面的结果，**不代表进程只提交了约 101 MB**；更保守的专用字节平均 525.3 MB/最大 529.9 MB 才反映已提交内存，也都在 550 MB 目标内。

### 7.2 最终构建的范围与可靠性检查

- **在线图库加入后尚未重新执行新的 2 小时长跑**：上述 2h 结果属于桌面播放核心的上一候选 FF7B。最终构建 CD3B 的改动只涉及在线图库页面/下载导入路径；最终构建已通过 87+64+68+19 项自动回归、17 张图库界面实测、安装/启动/卸载验证；桌面播放核心代码未改动。最终验收时如实保留此范围限制。
- 已执行：停止/继续、启动恢复、单实例唤回、正常退出恢复原壁纸、在线源回退、安装/卸载与自启动清理、便携启动、图库按需下载/校验/导入/设为桌面。
- **未执行/未真机验证**：真实休眠/唤醒、Explorer 重启实测、物理显示器热插拔/断开恢复；本机单屏且为自动化会话。Windows 11、多显示器、不同 DPI/GPU 未验证。

## 8. 官方源、在线图库、静态发布目录与发布流程

- **内置官方目录**仍为 3 个包/7 项：山海晨昏（CC0，3 图片）、流光夜色（CC0，2 GIF）、开源动画：大雄兔（CC BY 3.0，MP4+WebM），版本 1.0.0；包 ZIP 哈希仍为 `a07aedb0…`、`fc004e93…`、`d61d3221…`。重新生成 feed 只更新了 `generatedAt`、更新说明文字与 feed 哈希（`B72117EA…`）。
- **在线图库**：`release-assets/OpenGallery/` 中 `catalog.json` + `nature/` 10 张 + `cosmos/` 7 张 + `CREDITS.md`；`scripts/build-gallery.py` 生成 `gallery-site/gallery.json` 与 640×360 缩略图；`scripts/build-pages.ps1` 把 `gallery.json`、缩略图从 `gallery-site` 和 17 张完整图片从 `release-assets/OpenGallery` 复制进 `release-site/`。GitHub Actions 在部署前复制完整图片（`release-site/gallery/images/` 不进入 Git，避免重复存储）。
- 本地构建的 `release-site/` 共 51 个文件：base 17 个（发布页/首页、feed、gallery.json、许可、发布说明、3 个官方包/封面、licenses）+ 17 张图库缩略图 + 17 张图库完整图片。Pages 部署时工作流再加入 `downloads/` 下的 3 个备用下载文件（安装包、便携 ZIP、`SHA256SUMS.txt`），因此公网站点共 54 个文件；这些文件不进入 Git，安装包中也不包含图库图片。
- **GitHub Pages 备用下载**：`scripts/pages-download-mirror.html` 提供“本站直接下载”HTML 区块，`scripts/build-pages.ps1` 把它插入 `index.html` 与 `release.html` 的第一张下载卡片之后；镜像二进制不提交到 Git。`tests` 与安装包内容均不变。
- 本地哈希校验：官方 feed 的 3 个 ZIP/7 项/3 个封面与本地哈希一致；在线图库 `gallery.json` 的 17 项图片大小/SHA-256、17 张缩略图存在性由 GalleryHarness 验证；公网 URL 与备用直链已按第 9 节实测。
- GitHub Desktop 4.0.1 由用户安装并登录；GitHub CLI 2.108.0 由用户授权安装到工作区工具目录（官方 SHA-256 `fbf16c54…` 与 GitHub, Inc. Authenticode 校验），用户通过浏览器设备码以 `zaqu-12` 登录，仓库权限为 admin/push。当前网络到 `github.com` 间歇性，发布操作需重试/必要时临时本地隧道；凭据不进入仓库/产物。
- `.github/workflows/pages.yml`：main 分支 `release-site/**` 或工作流变化触发（也支持手动触发）；先在 runner 上从 `release-assets/OpenGallery` 复制 17 张图到 `release-site/gallery/images`，再从公开的 `v1.0.0` Release 下载安装包、便携 ZIP 与 `SHA256SUMS.txt` 到 `release-site/downloads/` 并逐文件核对大小/SHA-256，最后上传 `release-site` 到 Pages（需要 Pages Source=GitHub Actions 与 `contents: read`、`pages: write`、`id-token: write` 权限）。

## 9. 公开发布与公网验收

**状态：已完成（2027-01-01，本地时间约 17:28–17:42 推送/部署/发布；备用下载追加至 18:27；证据生成到 18:29）。** 用户授权后完成了公开源码推送、GitHub Pages 部署与 v1.0.0 Release 发布，并按用户要求追加 GitHub Pages 备用下载；实测结果如下：

1. **公开仓库**：[https://github.com/zaqu-12/LiveWall](https://github.com/zaqu-12/LiveWall)，匿名 GitHub API 确认 `private=false`、默认分支 `main`、许可证识别为 **GPL-3.0**。最终发布提交为 `e846ace6449ebc9e1b49f2775ff779351889930e`；标签 **`v1.0.0`** 指向同一提交。公开内容/树核对包含 README、LICENSE、SECURITY、`docs/`、`src/`、`tests/`、`release-assets/OpenGallery/`（17 张源图与 CREDITS）与 `gallery-site/`；GPL-3.0 LICENSE（35,149 字节）与逐项署名可见。
2. **GitHub Pages**：已启用，`build_type=workflow`；Actions 运行 `53119411350`（Deploy LiveWall release site）所有步骤 **success**，包括 “Include full-resolution online gallery images” 复制 17 张完整图片。公网基址：[https://zaqu-12.github.io/LiveWall/](https://zaqu-12.github.io/LiveWall/)。
   - 首页与 `release.html` 返回 HTTP 200（初始部署 6,924 字节；追加备用下载区块后为 7,964 字节，见本条下方第 7 项），包含在线图库说明及动态 Release/源码链接脚本（脚本按 GitHub Pages 的 host/path 生成 `https://github.com/zaqu-12/LiveWall` 与 `/releases/latest`）。
   - `feed.json` 返回 200（5,023 字节）：schemaVersion 1、app.latestVersion 1.0.0、**3 个官方包/7 项**；3 个官方包（235,873 / 1,207,311 / 6,288,961 字节）与 3 个封面的下载 SHA-256 全部与清单一致。
   - `gallery.json` 返回 200（9,495 字节）：**17 项**、ID 唯一、每项均有 license/source/author；**17 张缩略图与 17 张完整图片全部 HTTP 200**，每张图片的字节数与 SHA-256 均与清单一致（如 `nature-wilderness` 1,990,661 字节，`07C71783…`）。
   - `LICENSE`（GPL-3.0）与 `THIRD-PARTY-NOTICES.md`（含在线图库许可与署名）可访问。公网核验脚本结果：**TOTAL failures: 0**；证据：`docs/evidence/stage-5/public-pages-verification.txt`。
3. **GitHub Release**：`v1.0.0` 于 2027-01-01T09:42:37Z 正式发布（非草稿、非预发布），标题 **LiveWall 1.0.0**；[发布页](https://github.com/zaqu-12/LiveWall/releases/tag/v1.0.0)。三个资产均为 `uploaded`：
   - `LiveWall-1.0.0-setup.exe`：40,579,434 字节；GitHub 资产摘要 `sha256:a92d1e27cad1feaf0bfabbeefe9e4562176bc8fee7fa902f4a032a12499a84fe`。
   - `LiveWall-1.0.0-win64.zip`：67,272,244 字节；GitHub 资产摘要 `sha256:fdf63e505ec718ab0e1f794fc0257d506941fa813c54a5c34f1d70e4e5c20c06`。
   - `SHA256SUMS.txt`：261 字节；`sha256:03b9cbddc1e5df2630de091b81dc5b1f483759e490bc1fbd4e614588c48d9cb6`。
   - 公开资产经 Range 分块完整下载（安装包 39 块、便携 ZIP 65 块）后计算的 SHA-256 与本地构建物/第 10 节清单完全一致；证据：`public-release-asset-download.txt`、`public-release-verification.txt`。
4. **最终安装版（CD3B，默认官方源）公网实测**（隔离 `Stage4Test` 副本 + 独立数据，2027-01-01 18:07–18:08）：
   - “官方精选”显示 **“LiveWall 官方在线源”**、3 个官方包（山海晨昏/流光夜色/开源动画：大雄兔）、当前版本与目录最新均为 **1.0.0**，更新说明包含在线图库。
   - “在线图库”从 `https://zaqu-12.github.io/LiveWall/gallery.json` 加载 **17 张卡片**与 17 组“下载并设为桌面/仅下载到壁纸库”按钮。点击 `GallerySet_nature-wilderness`：下载 1,990,661 字节、SHA-256 校验通过、导入“苍翠荒野”（来源“官方精选 · 在线图库”）并开始桌面播放；界面状态为“已设为当前显示器的桌面壁纸”，测试库 1 项，Library/Thumbnails/GalleryCache 各 1 个文件。
   - 应用日志 **31 行、0 ERROR、0 WARN**，通过设置页正常退出（退出码 0）并恢复原 Windows 壁纸；测试副本与测试数据随后清理。证据：`public-pages-gallery-ui-session.txt`。
   - 离线/仅内置离线模式下的在线图库不可用逻辑已实现（由设置项与远程源可用性控制）；本次公网验收未重新执行断网切换，早先 FF7B 候选的回退/恢复测试见 `ui-feed-source-session.txt`，最终 CD3B 未重复该项真机测试。
5. **安全与合规**：提交前对 50 个文本候选文件做密钥模式扫描，**0 命中**；公开仓库/Release/Pages 未包含令牌、密码或真实用户素材；证据仅记录隔离测试数据。GPL-3.0、第三方声明与在线图库逐项署名（CC0、公有领域、NASA/JSC、NASA/ESA/CSA/STScI）均已公开。
6. **网络说明**：本次环境到 `github.com` 的 DNS 解析一度指向不可达地址，且 Release 大文件整文件下载中途停滞；推送使用 `git -c http.curloptResolve=...` 指向可达 GitHub 边缘地址，资产完整性用 Range 分块下载验证，未修改系统 DNS/hosts 或系统代理，也未将令牌写入仓库/证据。
7. **GitHub Pages 备用下载（2027-01-01 18:25–18:29 追加）**：为无法顺畅访问 `github.com` 的用户，首页与 `release.html` 新增“本站直接下载”区块（`#pages-downloads`），由 `https://zaqu-12.github.io/LiveWall/downloads/` 直接托管安装包、便携 ZIP 与 `SHA256SUMS.txt`，无需先访问 GitHub Releases 页面。提交 `985236b811e9b12248730b64bc788f2075b12e0c` 触发 Actions 运行 `53125512645`，全部步骤 **success**（包括“Include direct-download mirrors from v1.0.0 Release”与“Verify direct-download mirrors”）。公网页面 200（7,964 字节）含三条固定直链；镜像 URL 支持 Range，完整下载后两个大文件及校验清单的大小/SHA-256 与 Release 资产完全一致（安装包 40,579,434 字节 `a92d1e27…`、便携 ZIP 67,272,244 字节 `fdf63e50…`）。镜像文件在部署时从 `v1.0.0` Release 拉取，不进入 Git，安装包、Release 资产及其哈希均未改变。证据：`public-pages-mirror-verification.txt`。

## 10. 最终发布文件与校验值

| 文件 | 字节数 | SHA-256 |
|---|---:|---|
| `LiveWall-1.0.0-setup.exe` | 40,579,434 | `a92d1e27cad1feaf0bfabbeefe9e4562176bc8fee7fa902f4a032a12499a84fe` |
| `LiveWall-1.0.0-win64.zip` | 67,272,244 | `fdf63e505ec718ab0e1f794fc0257d506941fa813c54a5c34f1d70e4e5c20c06` |
| `LiveWall.exe`（便携目录内） | 351,232 | `cd3b180b084a7a38a19aec48177b162aeee66b01cbb3b1e60105a7019d2a1fb3` |
| `LiveWall.Core.dll`（便携目录内） | 123,392 | `e6a487f599d74a57ee34b06cbaeb0a7900183da031d1dcd93b07ac1f17aba97d` |
| `OfficialFeed/feed.json`（内置） | 5,023 | `b72117eaf5ed4fa6d1ade13e489be16b675f4c61f1a55b7cf986ca4700bf15d5` |
| `OfficialFeed/release.html`（内置） | 6,924 | `374493a110965409c5ddc188c2e6d0577c9545f0334a8bec1c2d9c77ad22d629` |

`SHA256SUMS.txt` 包含安装包、便携 ZIP 与 `LiveWall.exe` 三项；GitHub Release 上传安装包、便携 ZIP 与 `SHA256SUMS.txt`。安装包/程序均为未签名 `NotSigned`。本地构建产物在 `artifacts/stage5/`（不提交到 Git）；Release 资产必须来自同一批文件；在线图库由 Pages 按需提供，不进入安装包。

## 11. 验收标准逐项结果

| 编号 | 项目 | 开发者结果 |
|---|---|---|
| S5-01 | 正式名称与版本 | **通过**：界面/程序/清单/安装包/文档统一 LiveWall 1.0.0；README 不再使用工作代号 |
| S5-02 | GPL-3.0 与第三方材料 | **通过**：公开仓库识别 GPL-3.0 并含 LICENSE、第三方声明、在线图库 CREDITS 与逐项署名 |
| S5-03 | 开源仓库可构建性 | **通过**：最终提交 `b491751` 全新克隆还原/构建/四套回归通过；公开仓库 `main`（`e846ace`）内容可访问 |
| S5-04 | 安装包 | **通过**：未签名当前用户安装包；最终包隔离安装/卸载与体积核对通过；桌面快捷方式可选任务已验证 |
| S5-05 | 安装后运行与升级 | **通过（范围见 6.2）**：旧候选→最终包覆盖升级、安装版启动与数据保留实测；1.0.0 无更早公开版本 |
| S5-06 | 卸载与自启动清理 | **通过**：程序/快捷方式/卸载项/模拟自启动项清理、数据保留 |
| S5-07 | 长跑与可靠性 | **长跑构建 FF7B 通过**（2 小时 232 样本、无崩溃、0 ERROR/0 WARN、无持续增长）；最终 CD3B 未重复 2h 长跑，通过回归/UI/安装验证（范围见第 7 节） |
| S5-08 | 回归与性能 | **通过**：Stage4/3/2 **87/64/68** + 在线图库 **19**；最终 Release 构建 0 警告/0 错误；2h 长跑 CPU 0.642%、专用字节平均 525.3 MB |
| S5-09 | 公网官方源 | **通过**：Pages 部署成功；feed 3 包/7 项、gallery.json 17 项、17 张图片与缩略图、官方包/封面哈希全部公网核对通过；另提供安装包/便携 ZIP/校验清单的 Pages 备用直链 |
| S5-10 | 公开下载/更新页 | **通过**：Release v1.0.0 已发布，三资产公开下载并逐文件 SHA-256 校验通过；发布页动态链接脚本与发布说明可访问，并含 GitHub Pages 直接下载镜像 |
| S5-11 | 开源发布 | **通过**：公开仓库可见 GPL-3.0 LICENSE、完整源码、许可证、测试与在线图库素材 |
| S5-12 | 用户最终验收 | **待用户确认**：开发者发布与验证已完成，等待用户确认“第 5 阶段通过”/最终发布验收 |
| S5-13 | 在线图库与精简安装包（追加） | **通过**：17 张静态壁纸、相册式 UI、按需下载/校验/导入/设为桌面与 19 项回归通过；安装包不含图库图片；最终安装版已从正式 Pages 实测下载/校验/入库/设为桌面 |

## 12. 未验证范围、已知限制与未执行项

- **Windows 11、多显示器、不同 DPI/显卡未真机验证**；所有真机结果来自 Windows 10 22H2 单屏 1920×1080。不宣称这些环境已通过。
- **未签名**：没有代码签名证书，SmartScreen 可能提示未知发布者；完整性依赖 HTTPS、静态清单 SHA-256 与 GitHub 仓库权限，没有独立发布者签名或证书固定。
- **在线图库需要网络**：没有离线清单/缩略图缓存，也没有后台自动更新；离线或仅内置离线模式会让“在线图库”不可用，但已下载导入的壁纸仍可使用。图库按需下载失败会显示错误并保留库内已有素材。
- **在线图库范围**：当前包含 119 张静态 JPG（初始发布 17 张自然/宇宙，后续新增 102 张动漫/二次元、中国古风、科幻、机械、人物与风景）；不含动态 WebM。图片缓存位于 `%LocalAppData%\LiveWall\GalleryCache`，清理后重新下载；缩略图由 WPF 直接从同一官方站点加载。
- **长跑范围**：2 小时长跑在未含图库的 FF7B 构建上完成；最终 CD3B 未重新做 2h 长跑（见第 7 节），不把它表述为 CD3B 的 2h 结果。
- **未执行**：真实休眠/唤醒、Explorer 重启实测、物理显示器断开/热插拔、4K/多屏同时播放、从更早公开发行版升级（不存在）、静默自动更新（只打开下载页）。
- **截图限制**：CUA 窗口截图对 LiveWall/GitHub Desktop 返回 `WINDOW_CHANGED`，未取得新的 1.0.0 截图；使用 UI Automation 核对记录、应用日志与旧阶段截图作证据，不绕过该限制。界面测试证据包括 `online-gallery-ui-session.txt`。
- 官方内置内容保持 3 包/7 项，在线图库当前提供 119 张（首发 17 张，后续扩充至 119 张）；程序更新仅打开下载页，不自动安装；壁纸包更新增量保留旧素材；无账号、云同步或官方内容后台。

## 13. 用户最终验收

开发者已完成公开部署与最终发布验证（第 9 节）：

1. 公开仓库 [https://github.com/zaqu-12/LiveWall](https://github.com/zaqu-12/LiveWall) 可访问，`main` 最终提交 `e846ace6449ebc9e1b49f2775ff779351889930e`，标签 `v1.0.0` 指向同一提交；GPL-3.0 LICENSE、完整源码、许可证、测试、文档与在线图库素材/署名公开。
2. [GitHub Pages](https://zaqu-12.github.io/LiveWall/) 已部署；feed（3 官方包/7 项）、`gallery.json`（首发 17 项；后续扩充至 119 项，见第 14 节）、图片与缩略图返回 200 且哈希匹配；发布页与在线图库说明可访问，并提供 [GitHub Pages 备用下载](https://zaqu-12.github.io/LiveWall/release.html#pages-downloads)（安装包、便携 ZIP、校验清单，公网下载 SHA-256 与 Release 一致）。
3. GitHub Release [v1.0.0](https://github.com/zaqu-12/LiveWall/releases/tag/v1.0.0) 已发布安装包、便携 ZIP 与 `SHA256SUMS.txt`；公网下载后的 SHA-256 与本地/清单一致。
4. 最终安装版 `CD3B` 使用默认正式 Pages 源，在隔离测试数据上确认“官方精选”读取在线 feed（LiveWall 官方在线源、3 个包、版本 1.0.0），并在“在线图库”从正式公网加载 17 张卡片、下载 1,990,661 字节图片、SHA-256 校验、入库并设为桌面成功；日志 0 ERROR/0 WARN。
5. 开发者已清理测试副本与测试数据，真实默认安装版保持最终 `CD3B`、真实用户壁纸库 21 项不变。

**待用户最终验收**：请确认“第 5 阶段通过”或最终发布验收。**最终验收口径**：公网源码/许可证可见、Pages feed/发布页/在线图库可访问、Release 资产可下载且哈希匹配、应用内在线图库下载与设为桌面实测通过，并由用户确认。已知的范围限制（Windows 11/多显示器/真实休眠唤醒未验证、未签名、最终 CD3B 未重复 2 小时长跑、在线图库需要网络且当前为 119 张静态壁纸）见第 12 节，保留在验收结论中。

## 14. 在线图库后续扩充（2027-01-01）

- 应用户追加要求，保留初始 17 张自然/宇宙图片，新增 **102 张**：动漫/二次元 **18**（用户指定去掉候选 A06、A07）、中国古风 **4**、科幻 **20**、机械 **20**、人物 **20**、风景 **20**，合计 **119 项**。没有加入未授权的《凡人修仙传》素材；人物类使用公有领域/CC0 肖像画，不使用现代真人照片。
- 新增图片全部来自 Wikimedia Commons，许可包括 CC0 1.0、CC BY 2.0/3.0/4.0、CC BY-SA 2.0/2.5 CA/3.0/4.0 与 Public Domain；其中 **13 张 AI 生成**已标注。逐项作者、来源、许可、原始文件 URL 与修改说明见 `release-assets/OpenGallery/CREDITS.md`；Pages 公开发布 `OPEN-GALLERY-CREDITS.md`。初始 17 张文件与哈希保持不变；新增图片统一转换为最长边不超过 2560 像素的 JPEG（质量 90），缩略图为 640×360 居中裁剪。
- 图库流水线已解除硬编码：`scripts/build-gallery.py` 支持 1–200 项和任意分类子目录；`scripts/build-pages.ps1` 和 `.github/workflows/pages.yml` 复制 `release-assets/OpenGallery/` 下全部图片分类目录；`GalleryHarness` 不再断言 17 项。应用安装包和 Release 资产没有改变，仍为 v1.0.0；已有安装版刷新在线图库即可看到新内容。
- 本地验证：`gallery-site/gallery.json` 生成 119 项与 119 张缩略图；`release-site` 含 256 个文件（119 张图片 + 119 张缩略图 + 页面/feed/许可/署名等）；图库回归 **19 项全部通过**（清单/119 项文件 SHA-256、缩略图、非法 schema/哈希/重复 ID/跨站与本地 URL 拒绝、下载导入/重复复用/篡改拒绝）。证据：`docs/evidence/stage-5/gallery-harness-119.txt`。
- 部署与公网验证：提交 `fde3f50e060ec4019e35e5aaa551b47b3d116181` 推送到 `main`；Actions 运行 `53131293604` 全部步骤 **success**（含复制所有分类图片、备用下载镜像复制与校验、Pages 部署）。公网 `gallery.json` 返回 HTTP 200（67,671 字节、119 项），分类计数为 nature 10 / cosmos 7 / anime 18 / guofeng 4 / scifi 20 / mechanical 20 / people 20 / landscape 20；全部 **119 张图片**从公网完整下载并核对 SHA-256（119/119 通过），**119 张缩略图** HTTP 200，公开 `OPEN-GALLERY-CREDITS.md`（111,657 字节）可访问；公网核验 **TOTAL failures: 0**。证据：`docs/evidence/stage-5/public-pages-gallery-expansion.txt`。
