# 第 2 阶段证据索引

本目录保存第 2 阶段开发者验证的截图、日志、性能采样和自动测试输出。所有素材都是本机测试素材；截图中的中文文件名来自验收示例，不是正式内容包。

## 资源文件

| 文件 | 内容 |
|---|---|
| `app-session.txt` | 第 2 阶段界面验证会话的完整应用日志（应用数据目录中的 `Logs/livewall.log` 拷贝） |
| `harness-output.txt` | 数据层自动化测试的控制台输出；最终 `RESULT: ALL CHECKS PASSED` |
| `harness-log.txt` | 数据层自动化测试写入的 `livewall.log` |
| `performance-samples.csv` | 3 分钟托盘隐藏播放性能采样原始数据，每 5 秒一行，共 30 个样本 |
| `performance-summary.txt` | 性能采样汇总：CPU、工作集、专用字节、GPU 视频解码与 3D |

## 界面截图

| 文件 | 说明 |
|---|---|
| `library-empty.png` | 空素材库：深色主题、侧边导航、类型计数为 0、空状态引导与“即将推出”导航项 |
| `library-dark.png` | 导入五种示例素材后的壁纸库：3 列卡片、搜索、类型计数、排序、右侧详情检查器和选中描边 |
| `library-playing-video.png` | 1080p MP4 播放中：卡片“播放中”、详情按钮“正在使用”、底部播放栏；MP4 显示 60 fps |
| `library-playing-image.png` | 原创 PNG 图片设为壁纸后的详情、播放标记和底部栏 |
| `library-playing-gif.png` | 原创 GIF 设为壁纸后的类型、时长、格式和底部栏 |
| `playlists.png` | 最终播放列表页面：收藏夹 4 项、行号/缩略图/元信息、正在播放标记、底部栏 |
| `settings-dark.png` | 设置页深色主题（最终界面）：外观分段控件、数据目录与文件夹按钮、关于、退出和“即将推出”区域 |
| `settings-light.png` | 设置页浅色主题（最终界面）：内容区与原生标题栏均为浅色，底部栏可见 |

## 桌面截图

| 文件 | 说明 |
|---|---|
| `desktop-image.png` | 原创 PNG 图片全屏显示在桌面图标与文字后方 |
| `desktop-gif-a.png` / `desktop-gif-b.png` | 同一 GIF 壁纸先后两帧；中心区域 392,200 像素中 201,126 像素变化超过 4 个灰度级，确认逐帧动画 |
| `desktop-video-a.png` / `desktop-video-b.png` | 同一 MP4 壁纸先后两帧；中心区域 477,000 像素中 389,880 像素变化超过 4 个灰度级，确认视频播放 |
| `desktop-video-after-explorer-restart.png` | 资源管理器重启后约 2.3 秒自动重挂，MP4 继续在桌面图标后方显示 |
| `desktop-image-after-explorer-restart.png` | JPG 图片播放中资源管理器重启后的桌面；重挂约 2.3 秒 |
| `desktop-restored-after-stop.png` | 点击“停止”后恢复的原始 Windows 壁纸 |
| `desktop-restored-after-exit.png` | JPG 播放中点击“退出 LiveWall”后恢复的原始 Windows 壁纸 |

## 性能采样口径

- 测量时间（本地）：2027-01-01 10:13:54 — 10:16:57。
- 环境：Windows 10 专业版 22H2，i3-12100，UHD 730，单屏 1920×1080；普通权限测试副本。
- 条件：主窗口已关闭到托盘；Big Buck Bunny 1080p H.264 MP4（10 秒、60fps 测试片）循环播放；测量期间未操作界面。
- 脚本：`scripts/measure-stage2.ps1`，时长 180 秒、间隔 5 秒；CPU 为整机 8 逻辑处理器归一化口径，GPU 来自 `GPU Engine` 性能计数器。
- 结果：CPU 平均 0.526%、工作集平均 546.3 MB（≤550 MB）、GPU 视频解码平均 12.6%。详见 `performance-summary.txt`。

## 说明

- 截图由本机屏幕捕获保存，未修改界面内容；鼠标指针可能出现在截图中。
- 捕获界面/桌面的工具无法直接截取指定窗口，因此使用本机屏幕捕获；截图仅保存于本机项目目录，不作为产品内容分发。
- `app-session.txt` 中被记录为 `ERROR` 的两处是 Explorer 重启后新桌面短时间尚未就绪的首次重试；下一次重试均自动成功。
