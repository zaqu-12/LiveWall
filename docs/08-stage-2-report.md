# 第 2 阶段验收报告：素材库与界面骨架

- 完成日期：2027-01-01
- 结论：**开发者验证完成，功能与性能达到第 2 阶段目标；等待用户验收。**
- 尚待用户人工确认：托盘菜单真实鼠标点击/双击、文件/文件夹拖放导入、桌面图标点击与窗口遮挡回归（详见 [验收标准](07-stage-2-acceptance.md) 和 [运行说明](09-stage-2-run-instructions.md)）。

## 1. 阶段目标与结果

第 2 阶段的目标是把第 1 阶段的最小视频原型扩展成“有素材库、有界面骨架、可整理素材、可管理播放列表”的本地应用。本阶段已完成：

- 新的 WPF 应用 `LiveWall.App` 与可复用数据核心 `LiveWall.Core`。
- SQLite 素材库：壁纸、播放列表、播放列表成员关系的持久化。
- 本地导入与复制、SHA-256 去重、缩略图生成、元数据读取。
- JPG/PNG/GIF/MP4/WebM；其中视频继续使用 LibVLC，图片与 GIF 使用自绘桌面宿主。
- 壁纸库、壁纸详情、播放列表、设置四个界面区域，底部常驻播放状态栏。
- 深色/浅色/跟随系统主题；默认深色深色主题与已确认草图一致；标题栏颜色即时跟随。
- 托盘隐藏、关闭主窗口继续播放、再次启动唤回已有实例、设置页退出。
- 停止、退出、播放中删除素材时清理宿主并恢复原 Windows 壁纸；资源管理器重启恢复。
- 第 1 阶段原型和验收证据保持不动；本阶段新建项目可独立构建运行。

已确认但不属于本阶段的能力（多显示器、裁剪/缩放/速度、自动轮换、全屏暂停、自启动、官方精选、更新、安装包与代码签名）继续保留在路线图中，界面上以禁用项或“即将推出”显示。

![装有 5 张素材的壁纸库](evidence/stage-2/library-dark.png)

![1080p 视频壁纸在托盘隐藏状态下播放](evidence/stage-2/library-playing-video.png)

## 2. 验证环境

| 项目 | 内容 |
|---|---|
| 操作系统 | Windows 10 专业版 22H2，Build 19045.6456，x64 |
| CPU / GPU | Intel Core i3-12100 / Intel UHD Graphics 730，驱动 31.0.101.4575 |
| 内存 / 显示器 | 单屏 1920×1080；未使用多显示器或不同缩放 |
| .NET Framework | 4.8（Release 528372），64 位进程 |
| 构建工具 | .NET SDK 10.0.405；只用于构建，运行时仍是 .NET Framework 4.8 |
| 运行时组件 | LibVLCSharp 3.10.2、LibVLCSharp.WinForms 3.10.2、VideoLAN.LibVLC.Windows 3.0.24、System.Data.SQLite.Core 1.0.119 |
| 数据目录 | 测试使用 `--data-dir E:\AI\logs\stage2\ui-data`；默认数据目录为 `%LocalAppData%\LiveWall` |
| 启动方式 | 普通用户测试副本通过资源管理器快捷方式启动；Medium 完整性级别；没有以管理员身份运行 |
| 验证日期 | 2027-01-01 09:51 — 10:19（本地时间） |

本阶段的低权限说明与第 1 阶段相同：工作区内的 exe 带低完整性标签，直接启动时 Windows 会限制桌面挂接。交付包放在普通用户可写目录；复制给他人时使用 ZIP 解压。正式用户从普通文件夹双击即可，不需要管理员权限；本机验收另建了普通权限测试副本用于自动化。

## 3. 实现结构

### 3.1 LiveWall.Core

- `Models/`：`WallpaperItem`、`Playlist`、`ImportResult`、`MediaKind`。
- `Services/WallpaperRepository.cs`：SQLite 表 `Wallpapers`、`Playlists`、`PlaylistItems`；外键级联、事务化更新、每连接启用外键。
- `Services/LibraryService.cs`：素材库导入、文件复制、SHA-256 去重、播放列表 CRUD、成员关系与集合替换。
- `Importing/MediaMetadataReader.cs`：图片/GIF 用 GDI+ 读取分辨率、GIF 帧延迟并生成 480×270 封面；视频从 Windows Shell 读取元数据并获取缩略图。
- `Importing/WebmMetadataReader.cs`：当 Windows Shell 无法给出 VP9 WebM 的分辨率/帧率时，直接解析 EBML 的 `Info`、`Tracks` 元素；只读元数据并跳过媒体数据。
- `Importing/ShellMediaHelper.cs`：Shell 扩展属性与 `IShellItemImageFactory` 缩略图；MP4 帧率从 Windows 的千分之一 fps 单位归一化为 fps。
- `Settings/`：JSON 设置与 `Dark/System/Light` 主题枚举。
- `AppPaths` / `AppLog`：以数据目录为中心的文件布局与追加式文本日志；路径可被 `--data-dir` 覆盖。

### 3.2 LiveWall.App

- `MainWindow`：220 px 侧边栏、四个页面、固定底部播放栏、托盘图标、拖放与导入进度层、退出与隐藏逻辑。
- `Views/LibraryView`：搜索、类型筛选、排序弹层、240 px 卡片网格、空状态、详情检查器、导入/设为壁纸/加入播放列表/删除操作。
- `Views/PlaylistsView`：列表管理、壁纸选择器、条目序号/缩略图/元信息、移除按钮、播放中标记。
- `Views/SettingsView`：主题分段控件、数据目录与文件夹入口、关于与退出、以后能力说明。
- `Dialogs/`：主题化的文字输入、删除/错误/信息确认、导入摘要、加入播放列表、壁纸选择器。
- `ThemeManager`：切换 `ThemeDark.xaml`/`ThemeLight.xaml`，读取 `AppsUseLightTheme`，响应系统设置变更；窗口标题栏使用 DWM 深色属性并在运行时强制重绘。
- `ChromeWindow`：保留 Windows 原生标题栏/边框的窗口基类，设置主题背景、字体和 DPI 设置。

### 3.3 桌面播放

- 第 1 阶段的 `WorkerW` 挂接、`WS_CHILD`/`SetParent` 顺序、资源管理器重启检测与重试逻辑迁移到新的 `LiveWall.App.Desktop`。
- 视频宿主：WinForms `VideoView` + LibVLC，`input-repeat` 在输入层循环，默认静音与硬件解码。
- 图片/GIF 宿主：`DesktopMediaCanvas` 自绘；GIF 在一个内存流中逐帧 `SelectActiveFrame`，按帧延迟启动 UI 定时器循环播放，避免一次解码全部帧的内存峰值。
- 新会话对象在 Explorer 重挂时先“退役”旧宿主，再新建宿主；不阻塞释放已经失效的旧播放器。
- 停止/退出/切换/删除时释放活动宿主、播放器和媒体，并在宿主移除后调用 `SystemParametersInfo(SPI_SETDESKWALLPAPER, …)` 重新应用系统当前配置的图片壁纸。
- 单实例：`Local\LiveWall.SingleInstance` 互斥量；第二次启动通过命名事件唤回已有主窗口，然后干净退出。

## 4. 验证结果

### 4.1 数据层自动化测试

可执行程序：`tests/LiveWall.Stage2Harness/bin/Release/net48/LiveWall.Stage2Harness.exe`。

测试数据目录每次重建，测试结束后保留以便检查；完整输出见 [harness-output.txt](evidence/stage-2/harness-output.txt) 与 [harness-log.txt](evidence/stage-2/harness-log.txt)。

| 检查项 | 结果 |
|---|---|
| 五种格式全部导入（PNG、JPG、GIF、MP4、WebM） | 通过，5 张 |
| 重复副本跳过并报告 | 通过，1 个 |
| 损坏 MP4 与不支持的 `.txt` 说明原因 | 通过，2 个失败；“无法解析视频文件”“不支持的文件类型” |
| 每种素材的受管副本和缩略图存在 | 通过 |
| 图片/视频分辨率、GIF 时长、视频时长、帧率 | 通过 |
| MP4 帧率归一化为 60 fps，VP9 WebM 解析为 30 fps | 通过（包含 `FrameRateText` 标签检查） |
| 删除原始导入目录后受管文件和缩略图仍可用 | 通过 |
| 重建服务实例模拟重启，素材与标题保留 | 通过 |
| 再次导入现有文件不新增且报重复 | 通过 |
| 播放列表创建、去空白、空名/重名拒绝、重命名 | 通过 |
| 重复加入去重、数量维护、移除 | 通过 |
| 同一壁纸加入多个播放列表、成员集合替换 | 通过 |
| 删除播放列表保留素材并删除关系 | 通过 |
| 删除壁纸：受管文件、缩略图、列表关联与数量级联 | 通过 |
| 设置默认深色及主题持久化 | 通过 |

数据层测试最终结果：`RESULT: ALL CHECKS PASSED`。

### 4.2 界面自动化与人工操作路径

通过 Windows UI Automation 操作普通权限测试实例并截图确认。测试脚本不替代真实鼠标验收，但完成了以下实际操作路径：

1. **空库启动**：首次启动显示深色；导航、搜索、筛选、排序、空状态引导和“即将推出”禁用项正常。证据：[library-empty.png](evidence/stage-2/library-empty.png)。
2. **一次导入 5 个文件**：打开文件选择器，多选五个示例，导入摘要“成功导入 5 张壁纸”；计数为全部 5 / 视频 2 / 图片 2 / GIF 1。再次导入同一 GIF 显示“没有新增壁纸/已经在素材库中”。证据：[harness-output.txt](evidence/stage-2/harness-output.txt) 与 `app-session.txt`。
3. **搜索/筛选/排序**：搜索“海”仅显示海面晨光；视频筛选显示大雄兔两个版本；排序切到“名称”后列表按名称排列；删除选中 GIF 后搜索无匹配时显示筛选空状态及“清除搜索和筛选”按钮。
4. **详情检查器**：显示缩略图、类型、分辨率、大小、时长、帧率、格式、导入时间、来源；MP4 显示 `1920 × 1080`、`00:10`、`60 fps`、`MP4`；WebM 显示 `640 × 360`、`00:10`、`30 fps`、`WEBM`；图片不显示时长/帧率行。
5. **设为壁纸与底部栏**：PNG、GIF、MP4、WebM、JPG 均成功应用；主窗口保持打开，卡片显示“播放中”，详情按钮禁用并显示“正在使用”，底部栏显示标题、类型/时长和“主显示器”。证据：[library-playing-video.png](evidence/stage-2/library-playing-video.png)、[library-playing-gif.png](evidence/stage-2/library-playing-gif.png)。
6. **播放列表**：通过详情面板的“加入播放列表”一次新建“我的收藏”和“夜间氛围”，两者同时包含极光山脉；进入播放列表页，显示两个列表及数量；在壁纸选择器中添加其余素材，收藏夹变为 5 项；移除流光后为 4 项；将“我的收藏”重命名为“收藏夹”；删除“夜间氛围”后收藏夹保留；在素材库删除正在播放且属于收藏夹的流光时，先停止播放并恢复系统壁纸，再级联从列表和素材库移除；从原文件重新导入流光成功，素材总数回到 5。证据：[playlists.png](evidence/stage-2/playlists.png)。
7. **主题**：深色 → 浅色 → 跟随系统（系统为浅色，实际显示浅色）→ 深色均成功；标题栏即时刷新；重启后设置保留。证据：[settings-dark.png](evidence/stage-2/settings-dark.png)、[settings-light.png](evidence/stage-2/settings-light.png)。
8. **设置入口**：显示数据目录路径；点击“打开日志文件夹”打开标题为 Logs 的资源管理器窗口。设置页的“退出 LiveWall”可退出程序。
9. **托盘隐藏/单实例**：在 MP4 播放中点击主窗口关闭按钮，窗口 `isOnScreen=false`，日志“Main window closed to tray.”后继续出现 Playback progress；再次从资源管理器快捷方式启动，`LiveWall` 只有一个应用实例，已有主窗口重新可见且底部栏仍在播放。日志新增“Main window restored by a second launch request.”。
10. **停止/删除/退出**：
    - 点击“停止”：日志依次记录 player.Stop、宿主释放、原 Windows 壁纸重新应用、媒体对象释放；底部栏隐藏；桌面截图恢复原壁纸。
    - 删除正在播放的流光：确认弹窗明确显示“1 个播放列表中”和“正在播放…先停止…”；确认后已停止并恢复壁纸，素材库剩余 4，收藏夹剩余 4。
    - 在 JPG 播放中点击设置页“退出 LiveWall”：退出码 0，日志记录宿主释放、原壁纸重新应用、会话结束；桌面截图恢复原壁纸；没有任何标题包含 LiveWall 或 wallpaper host 的残留窗口。证据：[desktop-restored-after-stop.png](evidence/stage-2/desktop-restored-after-stop.png)、[desktop-restored-after-exit.png](evidence/stage-2/desktop-restored-after-exit.png)、[app-session.txt](evidence/stage-2/app-session.txt)。

### 4.3 桌面显示与恢复

| 场景 | 结果 | 证据 |
|---|---|---|
| PNG 图片全屏桌面壁纸 | 在图标与文字下方居中裁剪铺满 | [desktop-image.png](evidence/stage-2/desktop-image.png) |
| GIF 动图 | 两帧截图中心区域 392,200 像素中 201,126 像素变化（51.28%） | [desktop-gif-a.png](evidence/stage-2/desktop-gif-a.png)、[desktop-gif-b.png](evidence/stage-2/desktop-gif-b.png) |
| 1080p MP4 H.264 | 在图标后方循环；两帧区域 81.74% 像素变化；日志时间为 10 秒并循环回绕 | [desktop-video-a.png](evidence/stage-2/desktop-video-a.png)、[desktop-video-b.png](evidence/stage-2/desktop-video-b.png) |
| VP9 WebM | 导入成功，桌面挂接成功，LibVLC 状态到 Playing，5 秒进度到 4967 ms；未做两帧差分截图 | `app-session.txt` |
| 播放中重启 Explorer（MP4） | 09:59:28.237 丢失宿主，第一次重试因新桌面尚未就绪失败；09:59:30.506 重试，09:59:30.529 重挂成功，约 2.3 秒；9:59:31 进入 Playing | [desktop-video-after-explorer-restart.png](evidence/stage-2/desktop-video-after-explorer-restart.png) |
| 播放中重启 Explorer（JPG） | 10:18:28.442 丢失宿主，10:18:30.737 图片宿主重挂成功，约 2.3 秒；恢复后图片继续显示 | [desktop-image-after-explorer-restart.png](evidence/stage-2/desktop-image-after-explorer-restart.png)、`app-session.txt` |
| GIF 恢复 | 复用同一图片宿主挂接路径，未单独做 Explorer 重启复测 | — |
| 停止后原 Windows 壁纸 | 重新应用原图；桌面截图显示原壁纸已恢复 | [desktop-restored-after-stop.png](evidence/stage-2/desktop-restored-after-stop.png) |
| 播放中退出 | 清理、恢复、进程结束均正常 | [desktop-restored-after-exit.png](evidence/stage-2/desktop-restored-after-exit.png) |

### 4.4 性能

测量条件：主窗口关闭到托盘、单屏 1920×1080、Big Buck Bunny 1080p H.264 10 秒循环、硬件解码（`--avcodec-hw=any`）、普通权限测试副本、主窗口隐藏在托盘、测量期间不操作界面，持续 180 秒、每 5 秒采样一次，共 30 个样本。GPU 通过 Windows 性能计数器采集。原始数据见 [performance-samples.csv](evidence/stage-2/performance-samples.csv) 和 [performance-summary.txt](evidence/stage-2/performance-summary.txt)。

| 指标 | 第 1 阶段原型 | 第 2 阶段应用 | 目标/说明 |
|---|---:|---:|---|
| 整机 CPU 平均 / 峰值 | 0.591% / 1.280% | **0.526% / 1.185%** | 平均 ≤5%，通过 |
| 单逻辑核心等效 CPU 平均 | — | 4.208% | 8 线程归一化前 |
| GPU 视频解码平均 / 峰值 | 约 12.5% / — | **12.6% / 17.7%** | 仅解码引擎，未计入 3D 引擎 9.8% |
| 工作集平均 | 504.8 MB | **546.3 MB** | 用户校准目标 ≤550 MB，通过（余量约 3.7 MB） |
| 工作集最小 / 最大 | 496.0 / 514.4 MB | 521.5 / **551.1 MB** | 最大值略高于 550 MB；验收口径是平均值 |
| 工作集开始 → 结束 | 507.8 → 504.6 MB | 550.6 → **541.8 MB** | 结束低于开始，无持续上升 |
| 专用字节平均 / 最大 | 495.1 / 499.7 MB | 513.9 / 518.5 MB | — |
| 长跑 | 10 分钟无崩溃、无持续增长 | 本阶段 3 分钟无崩溃、无持续增长 | 第 2 阶段新增功能后目标仍为 3 分钟采样；第 5 阶段再做至少 2 小时长跑 |

结论：平均 CPU 远低于目标，工作集平均值低于 550 MB 目标。**内存余量只剩约 3.7 MB**，第 2 阶段通过但后续增加功能前应继续优化（例如在主窗口隐藏时释放更多 WPF 图像缓存、减少常驻控件）。不能仅凭第 1 阶段的 10 分钟结果宣称第 2 阶段 10 分钟长跑已验证；本阶段记录的是 3 分钟采样。

## 5. 过程中发现并修复的问题

1. **WebM 元数据缺失**：Windows Shell 能提供 WebM 时长和缩略图，但不给 VP9 WebM 的分辨率和帧率。新增 `WebmMetadataReader` 解析 EBML；样例 WebM 现在正确显示 640×360、30fps、10 秒。
2. **MP4 帧率单位错误**：Shell 的 `System.Video.FrameRate` 以千分之一 fps 返回（60fps 为 60000），最初详情页显示为“60000 fps”。已归一化为 60fps，并对旧数据库中的值做兼容显示；自动化测试锁定了 60/30fps 的数值和标签。
3. **浅色主题标题栏不更新**：仅调用 `DwmSetWindowAttribute` 时内容区变浅色但标题栏仍黑；尝试 SetWindowPos/RedrawWindow 无效。最终在设置属性后发送 `WM_NCACTIVATE` 的 FALSE/TRUE 并重绘非客户区，实测浅色与深色即时切换生效。
4. **单实例与重新打开**：为保证关闭到托盘后再次双击能重新打开，同时避免两个播放实例争抢桌面，加入单实例命名互斥量和激活事件；设置页增加退出入口。第 1 阶段原型的托盘/关闭逻辑保持不变。
5. **初始启动测试受阻**：工作区 exe 带低完整性标签，直接启动会失败；按第 1 阶段方式在普通权限目录建立测试副本和快捷方式后通过。交付包始终要求从普通文件夹运行，不将低权限测试现象当作应用缺陷。

`app-session.txt` 中的两条 `ERROR` 是资源管理器重启后第一次重试时桌面尚未就绪的预期日志；随后均自动重试成功，没有遗留错误。

## 6. 已知限制与技术债

- 托盘菜单真实鼠标点击/双击、跨窗口文件拖放、桌面图标点击和窗口遮挡是待用户人工确认的项；自动测试不伪装成已经验证。
- GIF 的 Explorer 重启恢复走与 JPG 相同的 `ImageWallpaperHost` 路径，但未单独做重启复测。
- 第 2 阶段图片/GIF 默认居中裁剪铺满，视频暂时使用 VLC 默认等比适配；统一裁剪/缩放策略属于第 3 阶段。
- Windows 11、多显示器、不同 DPI/缩放和不同显卡未真机验证。
- 内存平均值达标但余量偏窄；后续功能增加前需要继续关注。
- 仅为便携版 ZIP；安装包、代码签名、正式开源许可证和完整第三方合规材料仍在后续阶段。
- 主题标题栏刷新只在当前 Windows 10 22H2 实机验证；Windows 11 的 DWM 行为需真机复核。
- 删除壁纸后，其历史“上一次播放”对象会从服务记忆中清除；尚未实现持久化上次播放项，第 3 阶段再结合轮换与每屏分配完善。

## 7. 交付物

- 新应用源码：`src/LiveWall.App/`
- 数据核心源码：`src/LiveWall.Core/`
- 自动化测试：`tests/LiveWall.Stage2Harness/`
- 构建与验证脚本：`scripts/generate-stage2-samples.py`、`scripts/generate-livewall-icon.py`、`scripts/measure-stage2.ps1`
- 普通权限可运行文件夹：`artifacts/stage2/LiveWall-Stage2-win64/`
- 可分发包：`artifacts/stage2/LiveWall-Stage2-win64.zip`
- 界面与信息架构设计：`docs/06-stage-2-ui-design.md` 与 `docs/design/stage2/`
- 验收标准：`docs/07-stage-2-acceptance.md`
- 运行与人工验收步骤：`docs/09-stage-2-run-instructions.md`
- 证据目录：`docs/evidence/stage-2/`

交付包只包含应用运行文件、x64 视频引擎、验收用 `Samples`、运行说明和第三方声明；不包含本机测试数据、个人文件或性能日志。

交付包校验：

- `LiveWall-Stage2-win64.zip`：59,170,943 字节（约 56.4 MiB），共 440 个条目；仅含 x64 视频引擎与 SQLite 原生库，不含 `.pdb`、x86 或 arm64 运行文件。
- ZIP SHA-256：`D293702459513884D9399F9082A24C86D75BB38CFF4A0893C00891BF640B905F`
- `LiveWall.exe` SHA-256：`E9482942EA1062642A8B8E35770BCCDC6D3FFE4C9BA8E715F0DB6214C6F3BF12`
- `LiveWall.Core.dll` SHA-256：`ADFF9B3A0165222D167F8ED850116AB3802FB09EBAC92AF69B4215197667BFA2`

## 8. 下一步

用户按 [第 2 阶段运行说明](09-stage-2-run-instructions.md) 手动验收并在对话中反馈“第 2 阶段通过”后，才进入第 3 阶段“可日用核心闭环”：每屏播放会话与分配、裁剪/缩放/速度、间隔与每日定时轮换、全屏暂停、开机自启、托盘与每屏设置保存。
