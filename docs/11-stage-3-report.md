# 第 3 阶段验收报告：可日用核心闭环

- 完成日期：2027-01-01
- 结论：**已通过用户验收（2027-01-01，用户反馈“第 3 阶段通过”）。** 最终构建与交付包已生成；本报告保留开发者验证范围及仍待后续真机补测的项目。
- 验收边界：单屏 Windows 10 真机验证；多显示器、Windows 11、不同 DPI/GPU 仅完成规则测试或代码路径设计，明确留待后续真机确认。
- 用户验收步骤：[第 3 阶段运行与人工验收说明](12-stage-3-run-instructions.md)
- 验收标准与逐项结果：[第 3 阶段验收标准](10-stage-3-acceptance.md)
- 证据与日志索引：[第 3 阶段证据](evidence/stage-3/README.md)

## 1. 阶段目标与结果

第 3 阶段把第 2 阶段的“素材库 + 单屏播放”扩展为可日常使用的壁纸管理核心。最终构建为 **0.3.0**，已完成：

- **每显示器独立会话与持久化**：每块显示器保存自己的当前壁纸、播放列表、缩放模式、速度和轮换规则；壁纸库可指定目标显示器，应用只改变目标显示器。
- **显示器页面**：显示显示器信息、当前壁纸与播放状态，集中管理缩放、速度、播放列表、顺序/随机、间隔/每日轮换，并提供下一张、去壁纸库选择和停止此显示器。
- **裁剪与缩放**：图片与视频均提供适应（完整显示，必要时留黑边）、填充（居中裁剪铺满）、拉伸（铺满并改变比例），切换立即生效并保存。
- **播放速度**：GIF 与视频 0.25×—3.00×；图片播放时禁用控件。视频使用 LibVLC 速率，GIF 通过换算帧延迟实现。
- **自动轮换**：可为显示器分配播放列表；支持 1—1440 分钟间隔、多个每日 `HH:mm` 时刻、顺序/随机；每日触发后重置间隔计时，暂停期间不轮换，继续后逾期只触发一次。
- **全屏自动暂停**：检测到真正覆盖整块显示器的应用时自动暂停；默认仅暂停受影响的显示器，可切换为全部暂停；退出全屏后自动恢复。桌面、任务栏、LiveWall 自身、隐藏 UWP 和普通最大化窗口不误判。
- **手动控制**：主窗口底部栏提供暂停/继续和停止；托盘菜单提供打开、暂停/继续、下一张、开机自启动开关、退出。
- **开机自启动**：设置页和托盘共用当前用户启动项（`HKCU\...\Run`，值名 `LiveWall`），不需要管理员权限；带 `--autostart` 启动时主窗口隐藏到托盘但恢复已保存壁纸与轮换，再次手动启动唤回已有窗口。
- **清理与恢复**：启动时在显示主窗口前恢复每块显示器的壁纸；停止显示、切换壁纸、退出或删除引用时释放宿主并恢复原 Windows 壁纸；设置中清理已删除的壁纸/播放列表引用。
- **兼容与回归**：第 2 阶段旧设置、素材库、播放列表、主题、导入/搜索/筛选/排序和播放能力保持；第 2 阶段数据层回归在最终 Core 上重新运行通过。

![最终壁纸库：7 个素材、目标显示器选择器与底部暂停/停止](evidence/stage-3/library-final.png)

![最终显示器页面：当前壁纸、缩放/速度、播放列表与轮换状态](evidence/stage-3/displays-final.png)

![最终设置页：新增全屏自动暂停与启动/托盘卡片](evidence/stage-3/settings-stage3.png)

以下仍属于后续阶段：官方精选包与在线更新、安装包、代码签名、最终开源源码许可证及完整 LGPL/GPL 合规材料；“官方精选”在界面中保持“即将推出”。

## 2. 验证环境与测试素材

| 项目 | 内容 |
|---|---|
| 操作系统 | Windows 10 专业版 22H2，Build 19045.6456，x64 |
| CPU / GPU | Intel Core i3-12100 / Intel UHD Graphics 730 |
| 显示器 | 单屏 1920×1080（无第二块屏、无不同 DPI 缩放） |
| .NET Framework | 4.8（Release 528372），64 位进程 |
| 构建工具 | .NET SDK 10.0.405（只用于构建） |
| 运行时组件 | LibVLCSharp 3.10.2、LibVLCSharp.WinForms 3.10.2、VideoLAN.LibVLC.Windows 3.0.24、System.Data.SQLite.Core 1.0.119 |
| 应用数据目录 | 测试使用 `--data-dir E:\AI\logs\stage3\ui-data`；默认仍为 `%LocalAppData%\LiveWall` |
| 启动方式 | 普通用户测试副本 `Stage3Test`，通过资源管理器快捷方式启动；Medium 完整性级别，未以管理员运行 |
| 验证时间 | 2027-01-01 10:38 — 11:17（本地时间） |
| 最终构建 | Release；应用 0 警告、0 错误 |

测试素材：

- 第 2 阶段五个示例：极光山脉 PNG、海面晨光 JPG、流光 GIF（24 帧、约 60 ms 帧延迟）、大雄兔 1080p H.264 MP4（10 秒）与轻量 VP9 WebM（10 秒）。
- 新增 `4x3-scale-test.jpg`：本项目脚本原创绘制的 1200×900、4:3 图片，带侧边色条、上下色带、圆形与比例文字，便于肉眼识别裁剪和拉伸。
- 新增 4:3 测试视频 `sample-640x480.mp4`（640×480、5 秒、30 fps）：用于验证视频的三种缩放；导入界面时显示 640×480、00:05、30 fps。它来自 [mp4.to 的免费测试样本页面](https://mp4.to/samples/mp4/)，交付时重命名为 `4x3-video-test.mp4`，来源与哈希记录在 [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)。

本机与第 1、2 阶段相同：工作区中的 exe 带低完整性标签，不能直接挂接桌面，因此测试使用普通权限副本；产品交付包和 ZIP 位于普通用户目录，复制或解压后由普通权限运行即可。

## 3. 实现结构

### 3.1 LiveWall.Core

- `Models/PlaybackEnums.cs`：缩放模式 `Fit/Fill/Stretch`、轮换顺序 `Sequential/Random`、全屏暂停策略 `AffectedDisplay/AllDisplays`。
- `Models/DisplayDescriptor.cs` 与 `Settings/DisplaySettings.cs`：显示器标识和每显示器设置（壁纸、播放列表、缩放、速度、间隔、每日时刻、顺序、是否停止），含速度/间隔等规范化与钳制。
- `Settings/AppSettings.cs`：新增全屏暂停策略、显示器设置集合、选中目标显示器；保留 `theme`，兼容第 2 阶段仅含主题的 JSON。
- `Settings/SettingsService.cs`：按显示器读写设置、读写暂停策略与选中显示器、`Save()` 规范化、删除壁纸/播放列表时清理引用；设置文件读取兼容 UTF-8 BOM。
- `Playback/DailyTimeParser.cs`：解析并规范化多个 `HH:mm`，支持英文/中文逗号与分号、单数字小时、排序去重；拒绝非法时间。
- `Playback/RotationSchedule.cs`：间隔与每日时刻的统一调度，处理每日优先、间隔重置、同一分钟不重复、暂停/继续、逾期只触发一次和禁用状态。
- `Playback/PlaylistRotation.cs`：顺序循环、当前项缺失回到首项、单元素、空列表；随机不连续选当前项。
- `Playback/WindowDescriptor.cs` 与 `FullscreenPolicy.cs`：用窗口矩形、所属进程、shell/cloaked 状态判定真正全屏；按显示器计算受影响集合，支持“仅受影响”和“全部”两种策略。

### 3.2 LiveWall.App

- `Displays/DisplayCatalog.cs`：枚举 `Screen`、稳定显示器标识与显示名称。
- `Displays/StartupRegistration.cs`：写入/删除当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `LiveWall` 值，命令行包含 `--autostart`（测试数据目录时附带 `--data-dir`）并正确加引号。
- `Displays/FullscreenDetector.cs`：枚举顶层窗口并调用 `FullscreenPolicy`，忽略 shell、自身、隐藏/cloaked 与普通最大化窗口；新增所需 P/Invoke。
- `Playback/DisplayPlaybackSession.cs` 与重写的 `Playback/WallpaperPlaybackService.cs`：
  - 每块显示器独立会话，可分别播放图片、GIF 或视频；
  - 启动时恢复保存的壁纸、列表与轮换；
  - 缩放/速度实时应用到目标显示器并保存；
  - 间隔/每日轮换、顺序/随机、手动“下一张”；
  - 全屏自动暂停/恢复、手动暂停/继续、逾期间隔处理；
  - 本显示器停止清除当前壁纸并标记停止状态，手动下一张/开始会清除该状态；
  - 播放列表删除、壁纸删除时清理关联；保留资源管理器重启重挂与旧宿主退役逻辑。
- `Desktop/DesktopMediaCanvas.cs`、`ImageWallpaperForm/Host`、`VideoWallpaperForm/Host`：
  - 图片绘制支持适应/填充/拉伸、速度与暂停；
  - 视频以填充时使用超尺寸裁剪视图、适应使用等比视图、拉伸通过 LibVLC 画面比例设置；速度通过 `SetRate`，切换后立即生效；
  - GIF 按速度换算帧间隔，采用 `NearestNeighbor` 与 `HighSpeed` 渲染避免高倍速卡住 UI；静态图片仍使用高质量双三次缩放。
- `MainWindow`、`Views/DisplaysView`、`DisplayListItem`、`LibraryView`、`SettingsView`、`PlaylistsView`：
  - 启用“显示器”导航；新增显示器页及缩放/速度/播放列表/轮换控件；
  - 壁纸库详情新增目标显示器选择器，按目标显示使用状态；
  - 设置页新增全屏自动暂停与启动/托盘卡片；
  - 底部播放栏增加暂停/继续，显示当前壁纸、类型、时长、显示器与暂停状态；
  - 托盘菜单加入打开、暂停/继续、下一张、开机自启动开关、退出；关闭窗口继续驻留托盘；
  - 版本更新为 `0.3.0`，标题栏/主题与第 2 阶段一致。
- `StartupOptions` 与 `App`：支持 `--autostart` 隐藏启动但恢复壁纸，第二次正常启动唤回并激活已有主窗口，保持单实例。

### 3.3 兼容与数据设计

- 设置仍为本地 JSON；素材与播放列表仍在本地 SQLite。旧设置没有显示器记录时按已连接显示器生成默认记录，默认 `Fill`、1×、顺序、未启用轮换、全屏策略“仅受影响显示器”。
- 显示器以系统显示器标识（如 `\\.\DISPLAY1`）保存。断开后保留配置，重新连接时由服务重新匹配；本机无法验证物理热插拔，只有模型/规则测试。
- 全程不改变壁纸静音策略，视频不输出声音。

## 4. 验证结果

### 4.1 自动测试

**第 3 阶段规则与持久化测试**：`tests/LiveWall.Stage3Harness`，最终 **64 项通过、0 项失败**，输出见 [rule-harness.txt](evidence/stage-3/rule-harness.txt)。覆盖每日时间解析、间隔/每日调度与重置、暂停/逾期/跨天、顺序/随机、两显示器模型的全部暂停策略与窗口过滤、每显示器设置持久化、钳制与引用清理、旧设置兼容以及 UTF-8 BOM 设置读取。

**第 2 阶段数据层回归**：在最终 Core 上重建并运行 `tests/LiveWall.Stage2Harness`，使用 `test-assets/stage2` 样例，**68 项通过、0 项失败**，输出见 [stage2-regression-harness.txt](evidence/stage-3/stage2-regression-harness.txt)。导入五种格式、重复与坏文件处理、元数据、缩略图、播放列表、删除级联、主题持久化全部保持。

两个测试工程构建时只有 NuGet 漏洞审计源不可达的 `NU1900` 警告，不是代码或测试失败；应用 Release 构建为 0 警告、0 错误。测试辅助的 `tests/LiveWall.FullscreenProbe` 仅用于创建覆盖主屏的无边框测试窗口，不随产品分发。

### 4.2 实机功能验证

完整运行会话见 [stage3-session.txt](evidence/stage-3/stage3-session.txt)（10:38:56—11:17:30，373 行）。测试中为复现问题和重启应用多次结束会话，因此日志含多个会话开始；最后一次有正常结束标记。日志中无 `ERROR`；10:48:44 的一条 `WARN` 是有意复现设置 BOM 缺陷，修复后不再出现。

| 能力 | 开发者结果 | 关键证据 |
|---|---|---|
| 显示器识别、页面与单屏信息 | 通过（单屏） | 显示器页显示主显示器、1920×1080；`displays-final.png` |
| 壁纸库选择目标显示器并应用 | 通过（单屏） | 详情选择“应用到：主显示器”，应用后底部栏与显示器页同步；多屏分配由规则测试覆盖 |
| 每显示器设置保存/恢复 | 通过（单屏重启） | 单屏壁纸、列表、缩放、速度、轮换重启保留；多显示器 JSON 往返由 `rule-harness.txt` 覆盖 |
| 图片与视频适应/填充/拉伸 | 通过 | 4:3 图片和 4:3 视频各三张截图；切换日志为 `scale=Fit/Stretch/Fill`，最终恢复 `Fill` |
| 视频/GIF 速度与立即生效 | 通过 | 视频切 2× 并恢复；GIF 1×/2× 界面可操作，1× 复位；图片时速度控件禁用；重启保留 |
| 手动“下一张” | 通过 | 从大雄兔 1080p 切到海面晨光；从停止状态按下一张启动收藏夹首项极光山脉 |
| 顺序轮换、间隔与每日时刻 | 通过（顺序实机 + 规则全覆盖） | 10:58 每日触发、10:59 重置后的间隔触发；随机实机未逐次点选，由规则测试覆盖 |
| 手动暂停/继续、暂停不轮换 | 通过 | 11:01:16 暂停后播放时间保持，跨过到期点不切换；11:02:15 继续后只触发一次逾期轮换 |
| 全屏自动暂停/恢复 | 通过（单屏 + 规则测试） | 无边框全屏探针出现→`auto-paused`、播放器 Paused；关闭→`auto-resumed`、Playing；暂停全部设置持久化后恢复默认 |
| 开机自启动开关、隐藏启动、关闭删除 | 通过（设置页路径；用同一参数快捷方式模拟登录启动） | HKCU Run 写入/删除；`startup visibility: tray`、`Auto-start launch`；第二次启动唤回；托盘菜单中的同名开关列入人工确认；详见 [autostart-evidence.txt](evidence/stage-3/autostart-evidence.txt) |
| 启动恢复与单实例 | 通过 | 启动先恢复 GIF/视频，再显示窗口；再次启动唤回已有主窗口；仅一个进程 |
| 停止、退出、清理 | 通过（单屏） | 显示页停止与底部栏暂停已实测；退出退出码 0、原壁纸恢复、播放服务释放；资源管理器重挂代码保留，但本阶段未单独复测重挂（第 2 阶段已验收） |
| 关闭到托盘继续播放 | 通过 | 性能采样期间主窗口隐藏且视频持续播放；再次启动可唤回 |
| 系统托盘菜单真实鼠标操作 | **待人工验收** | 第 3 阶段代码已加入菜单项；自动验证了关闭到托盘、隐藏/唤回及界面等效操作，但未用真实鼠标逐项点击右键菜单 |

关键运行日志摘录（来源：[stage3-session.txt](evidence/stage-3/stage3-session.txt)）：

```text
10:55:37.381 Fullscreen app detected; auto-paused 主显示器 (mode=AffectedDisplay).
10:55:38.132 Player state changed on 主显示器: Playing -> Paused
10:55:58.383 Fullscreen app ended; auto-resumed 主显示器 (mode=AllDisplays).
10:55:59.142 Player state changed on 主显示器: Paused -> Playing

10:58:00.084 Rotating 主显示器 (Daily): 极光山脉
10:59:00.219 Rotating 主显示器 (Interval): 大雄兔-轻量

11:01:16.848 All wallpapers manually paused.
11:02:15.341 Manual pause cleared; active displays resumed unless a fullscreen app is present.
11:02:16.008 Rotating 主显示器 (Interval): 大雄兔-1080p

11:00:40.724 Auto-start launch: main window remains hidden in the notification area.
11:00:46.473 Main window restored by a second launch request.

11:13:19.707 Applying wallpaper 'sample-640x480' (Video) to 主显示器 ...
11:14:12.632 Original Windows wallpaper reapplied after playback stopped ...
11:14:12.692 Stopped wallpaper on 主显示器.

11:17:30.976 Playback service disposed.
11:17:30.978 Application exiting. Exit code: 0; startupCompleted: True
```

暂停期间的播放进度保持 6133 ms 不变（11:01:17—11:02:15 多次采样），证明画面冻结而不是仅停止轮换。全屏恢复日志中的 `mode=AllDisplays` 是因为测试期间把策略切到“暂停全部”后又切回默认；最终设置和界面均为 `AffectedDisplay`。设置页关闭自启动后日志记录 `Windows startup entry disabled.`，随后及清理时读取 HKCU Run 均无 `LiveWall` 值。

### 4.3 裁剪与缩放

图片 4:3（1200×900）与视频 4:3（640×480）均逐一实机切换并截图：

- **适应**：完整保留 4:3 画面，高度填满 1080，左右出现黑边。
- **填充**：居中放大铺满 1920×1080；4:3 素材上下内容被裁掉，不出现黑边、不改变比例。
- **拉伸**：铺满 1920×1080，圆形/文字与画面比例发生变化。

证据为 `scale-fit.png`、`scale-fill.png`、`scale-stretch.png`、`video-scale-fit.png`、`video-scale-fill.png`、`video-scale-stretch.png`，索引见 [第 3 阶段证据](evidence/stage-3/README.md)。视频最终恢复填充，图片最终恢复填充，底部栏和显示器页面同步。

### 4.4 性能

测量对象为最终候选构建（加入底部暂停按钮后的构建，`LiveWall.exe` SHA-256 `0A96C546B8808805E0535532F90AEB94E7DCFBC3564A613EC6B526479A53F652`），并非更早的中间构建。条件：主窗口隐藏到托盘、单屏 1920×1080、Big Buck Bunny 1080p H.264 10 秒循环、轮换关闭、普通权限测试副本、测量期间不操作界面；2027-01-01 11:09:22—11:12:25，持续 180 秒、每 5 秒采样，共 30 个样本。原始数据见 [performance-samples.csv](evidence/stage-3/performance-samples.csv)，汇总见 [performance-summary.txt](evidence/stage-3/performance-summary.txt)。

| 指标 | 第 2 阶段 | 第 3 阶段最终构建 | 目标/说明 |
|---|---:|---:|---|
| 整机 CPU 平均 / 峰值 | 0.526% / 1.185% | **0.462% / 0.804%** | 平均 ≤5%，通过 |
| 单逻辑核心等效 CPU 平均 | 4.208% | **3.697%** | 8 逻辑处理器归一化前 |
| 工作集开始 → 结束 | 550.6 → 541.8 MB | 546.1 → **548.0 MB** | 结束高于开始约 1.9 MB，未见持续增长趋势（仅 3 分钟） |
| 工作集最小 / 最大 / 平均 | 521.5 / 551.1 / 546.3 MB | 519.2 / **549.1** / **544.5 MB** | 平均 ≤550 MB，通过（平均余量 5.5 MB） |
| 专用字节平均 / 最大 | 513.9 / 518.5 MB | 523.1 / 527.3 MB | 专用字节平均高于第 2 阶段，需继续关注 |
| GPU 视频解码平均 / 峰值 | 12.6% / 17.7% | **12.7% / 17.9%** | 仅解码引擎 |
| GPU 3D 平均 / 峰值 | 未单列 | 9.8% / 10.2% | 仅 3D 引擎 |

结论：平均 CPU 与平均工作集满足阶段目标，工作集平均比第 2 阶段略低 1.8 MB，平均余量约 5.5 MB，但内存仍不宽裕；专用字节平均值上升约 9.2 MB，需要在后续优化或功能扩展时继续监测。最大值仍在 550 MB 附近（本阶段最大 549.1 MB），不能据此保证任意素材或更长时间下不超目标。本阶段只做 3 分钟稳态采样，未做 2 小时长跑、多显示器同时播放或 4K 性能测试。

**GIF 补充采样（非稳态长跑口径）**：改用最近邻缩放和高速重采样后，在测试副本播放流光 GIF、填充模式下用 6 秒进程 CPU 采样。优化后 1×：整机归一化 2.012%、单核 16.1%、工作集 202.9 MB；2×：整机 4.091%、单核 32.7%、工作集 209.4 MB。该采样在加入底部暂停按钮前一次构建上完成，之后未改动 GIF 渲染代码；详见 [gif-performance.txt](evidence/stage-3/gif-performance.txt)。3× 未采样，GIF 仍由 UI 线程逐帧绘制，倍速越高 CPU 越高。

### 4.5 第 2 阶段界面回归

最终构建实际完成了素材应用、GIF/视频播放、手动暂停/继续、全屏自动暂停/恢复、顺序轮换、托盘隐藏与再次启动唤回、停止/恢复与退出恢复；自动启动隐藏启动、注册表开关与最终删除也通过。数据层由 68 项 Stage2Harness 回归覆盖。第 2 阶段人工验收过的托盘鼠标、拖放、桌面图标和窗口遮挡未在本阶段重新逐项人工操作，需用户按第 3 阶段清单回归确认。

## 5. 过程中发现并修复的问题

1. **GIF 高倍速 UI 卡顿**：最初 GIF 动画帧沿用高质量双三次缩放，2× 时 UI 线程几乎被绘制占满，自动化读取界面超时。改为 Bilinear 后界面可操作，但 1× 进程采样仍约 11.791% 整机 CPU（单核 94.3%）、工作集 217.1 MB。最终对动画 GIF 改用 `NearestNeighbor` + `HighSpeed`（静态图片仍为高质量），1×/2× 整机 CPU 降至约 2.012%/4.091%，工作集 202.9/209.4 MB，界面在 1×/2× 下保持响应。3× CPU 更高，未承诺低开销。
2. **带 UTF-8 BOM 的设置文件无法读取**：用记事本类编辑器保存 `settings.json` 后，程序反序列化报“意外字符 ï”，降级到默认设置，之前的壁纸/显示器配置看似丢失。已在 `SettingsService` 按 BOM 识别编码读取，并新增自动测试；最终日志无该警告。
3. **底部栏缺少暂停/继续**：收尾复核发现底部常驻栏只有停止，用户必须进入显示器页才能暂停。最终构建在底部栏增加暂停/继续，按钮文字随状态切换；随后重新构建、复制到测试副本并完成上述最终运行与 3 分钟性能复测。

测试过程中还发生过测试副本更新时 libvlc 目录复制出重复嵌套目录的问题；只在测试副本上删除并重建后恢复，未进入产品包。最终交付包已核对只有 `libvlc\win-x64`，不存在嵌套重复、x86 或 `.pdb`。

## 6. 已知限制与待确认项

- **多显示器未真机验证**：本机只有一块 1920×1080。每显示器独立会话、暂停策略、保存与随机/顺序逻辑通过规则测试，但不能证明真实两屏的视觉分配、热插拔、不同缩放/DPI、跨屏全屏和不同 GPU 行为。正式支持多屏前必须补测，不能以本报告单屏结果替代。
- **Windows 11 未真机验证**：主题标题栏、桌面挂接、Explorer 与全屏检测只在 Windows 10 22H2 实测。
- **真实托盘菜单鼠标点击待人工验收**：菜单项已实现并可编译运行；自动流程未用真实鼠标逐项点击“暂停/继续、下一张、自启动、退出”，这些功能通过主窗口/设置页/同一服务路径验证。请按运行说明在托盘实际操作一次。
- **真实 Windows 登录自启动待人工确认**：本机用与注册表相同的 `--autostart` 参数及测试数据目录快捷方式验证隐藏启动、壁纸恢复与二次启动唤回，未真正注销/重启 Windows 后观察登录触发；设置页开关、注册表写入与最终删除均已验证。测试用启动项已移除，不会留在本机。
- **性能口径有限**：仅单屏 1080p 视频 3 分钟和 GIF 6 秒补充采样；没有 4K、多屏同时播放、2 小时长跑、休眠/唤醒或不同显卡数据。平均工作集余量 5.5 MB、专用字节上升，需要后续继续优化与长跑验证。
- **随机顺序**：仅在规则测试中验证不连续重复当前项、单元素和空列表；界面实机本轮主要验证顺序轮换和下一张，用户可按清单多点几次“下一张”确认随机观感。
- **容量与轮换范围**：每个显示器指定一个播放列表；随机不保证覆盖一轮内所有不重复项；系统唤醒/休眠与跨时区行为未专门测试（调度规则覆盖跨天和逾期一次）。壁纸始终静音，不输出音频。
- **发布物未完成**：源码仍不公开，许可证尚未最终确定（当前倾向 GPL-3.0）；无安装包、代码签名、正式官方内容包、在线更新和完整第三方许可证文本。这些属于第 4/5 阶段。

## 7. 交付物与校验

- 应用源码：`src/LiveWall.App/`（版本 0.3.0）
- 数据核心：`src/LiveWall.Core/`
- 自动化测试：`tests/LiveWall.Stage3Harness/`、`tests/LiveWall.Stage2Harness/`；仅开发测试的 `tests/LiveWall.FullscreenProbe/`
- 脚本：`scripts/generate-stage3-scale-sample.py`、`scripts/measure-stage3.ps1`、`scripts/generate-stage2-samples.py`、`scripts/generate-livewall-icon.py`
- 验收标准、报告与运行说明：`docs/10-stage-3-acceptance.md`、`docs/11-stage-3-report.md`、`docs/12-stage-3-run-instructions.md`
- 证据：`docs/evidence/stage-3/`（最终截图、64 项规则输出、68 项回归输出、会话日志、性能 CSV/汇总、GIF 补充采样、自启动记录）
- 普通权限可直接运行文件夹：`artifacts/stage3/LiveWall-Stage3-win64/`（本机生成，不纳入 Git）
- 可分发包：`artifacts/stage3/LiveWall-Stage3-win64.zip`

交付包只包含应用运行文件、x64 视频引擎与 SQLite 原生库、`Samples` 的 7 个验收样例、本阶段运行说明和第三方声明；不包含测试工程、测试数据、个人文件、日志、`.pdb`、x86/arm64 运行库。X64 视频引擎沿用第 2 阶段已验收版本，未纳入其他架构。

交付包校验（2027-01-01 最终打包后实测）：

- `LiveWall-Stage3-win64.zip`：**59,405,139 字节（约 56.65 MiB）**，ZIP 共 446 个条目（442 个文件 + 4 个目录条目），文件数与交付文件夹一致。
- ZIP SHA-256：`0FF241403EBB8512055DE0B7E84E5CA6E92EEE619891F5258E3B840F8689F06A`
- `LiveWall.exe` SHA-256：`0A96C546B8808805E0535532F90AEB94E7DCFBC3564A613EC6B526479A53F652`（交付文件、构建输出、已测试的 `Stage3Test` 副本三者一致）
- `LiveWall.Core.dll` SHA-256：`AFE71B50B0B8BF4B89CEE65946A71561A6FB6539064075B3E306C27E7E93DB67`
- 交付文件夹内 `README.md` 与 `docs/12-stage-3-run-instructions.md` 哈希一致；`THIRD-PARTY-NOTICES.md` 与仓库版本一致。
- 压缩包检查：仅 `libvlc\win-x64` 与 `x64` 运行库（libvlc 422 个文件、SQLite 原生库 1 个），无 `win-x86`、顶层 `x86`、嵌套 `win-x64\win-x64`、`.pdb`；含 7 个 Samples、根目录 README 与第三方声明。

## 8. 验收结果与下一步

1. 2027-01-01 用户回复 **“第 3 阶段通过”**，本阶段验收通过，达到“可日用版”里程碑。
2. 开源与许可证检查点已确认（2027-01-01）：阶段 4 继续暂不公开源码；主程序许可证按 GPL-3.0 推进，正式发布前补齐许可证文本、第三方声明和 README 后再公开。该决定记录于项目 README、需求基线和路线图。
3. 现已进入第 4 阶段“官方精选包与更新”，范围包括自制官方精选包、静态清单、下载与 SHA-256 校验、离线缓存、包更新和应用内更新检查跳转。真实多显示器、Windows 11、不同 DPI/GPU、真实托盘鼠标菜单和真实 Windows 登录自启动仍按运行说明留待后续真机补测，不因本阶段验收通过而标记为已验证。
