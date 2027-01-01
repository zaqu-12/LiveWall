# 第三方组件与素材说明（第 4 阶段）

本项目主体源代码在阶段 4 仍保持私有；用户已确认正式发布前采用 GPL-3.0，并补齐许可证文本、第三方合规材料和 README 后再公开源码。以下为截至第 4 阶段使用的第三方组件、官方精选素材和测试素材。当前交付包仅用于本机阶段验收，不是正式公开发行版。

## 运行时组件

- **LibVLCSharp 3.10.2 / LibVLCSharp.WinForms 3.10.2**
  - 项目：https://code.videolan.org/videolan/LibVLCSharp
  - 许可证：GNU Lesser General Public License v2.1 only（LGPL-2.1-only）
- **VideoLAN.LibVLC.Windows 3.0.24（libVLC 3.0.24）**
  - 项目：https://www.videolan.org/vlc/ ，源码：https://code.videolan.org/videolan/vlc
  - libVLC / libvlccore：LGPL v2.0 或更高版本；部分插件使用 GPLv3 或更高版本等更严格的许可证。
  - 交付包中包含 x64 的 libVLC 运行库及插件。正式公开分发前需补齐许可证文本、第三方声明，并最终确认主体许可证（当前建议 GPL-3.0）。
- **System.Data.SQLite.Core 1.0.119**
  - 项目：https://system.data.sqlite.org/
  - 许可证：System.Data.SQLite 由作者贡献至公共领域（public domain）；SQLite 本身亦为公共领域。
- **.NET Framework 4.8 / WPF / Windows Forms / System.Net.Http / System.IO.Compression**
  - 微软 Windows 组件，未重新分发运行框架。

第 4 阶段没有新增第三方运行时库；官方精选下载使用 .NET Framework 自带的 `System.Net.Http`，ZIP 与哈希校验使用框架自带的 `System.IO.Compression` 和 `System.Security.Cryptography`。

## 开发期工具（不随交付包分发）

- .NET SDK 10.0.405（仅用于构建面向 .NET Framework 4.8 的项目）
- MinGit 2.56.1.2（本地版本管理）
- Windows / .NET Framework 4.8 引用程序集
- Microsoft Edge 无界面模式（仅用于把界面设计稿渲染为 PNG）
- Pillow（仅用于生成原创测试图片、GIF 和应用图标）

## 应用图标

- LiveWall 应用图标由本项目使用 Pillow 原创绘制，不含第三方图形素材。

## 官方精选内容包（第 4 阶段新增）

- **原创官方壁纸包 `originals-horizons`（山海晨昏）与 `originals-motion`（流光夜色）**
  - 包含极光山脉、海面晨光、晨雾山谷三张 1920×1080 图片，以及流光、霓虹潮汐两张 960×540 GIF；封面由同一原创画面生成。
  - 由本项目脚本 `scripts/generate-stage4-feed.py` 使用 Pillow 程序化绘制，以 CC0 1.0 公共领域贡献发布（https://creativecommons.org/publicdomain/zero/1.0/）。
  - 这些图像、GIF、封面与 `OfficialFeed/feed.json` 属于正式官方精选目录的初始内容包，仍由本项目原创，不包含第三方图像素材。
- **官方精选包 `open-animation-bunny`（开源动画：大雄兔）**
  - 包含 10 秒 H.264 MP4 与 10 秒 VP9 WebM 两段片段，分别对应仓库测试素材 `大雄兔-1080p.mp4` 与 `大雄兔-轻量.webm`。
  - 原作：© 2008 Blender Foundation / www.bigbuckbunny.org，CC BY 3.0（https://creativecommons.org/licenses/by/3.0/）。
  - 转码来源为 Test-Videos.co.uk（https://test-videos.co.uk/）。在官方精选包、`Samples` 和测试目录中均保留作者、许可与来源说明；此包不属于本项目原创，不声称独占权利。
- **静态清单与页面**
  - `OfficialFeed/feed.json`、各包内 `pack.json`、`OfficialFeed/release.html` 由本项目生成与编写；包内文件使用原始媒体或本项目脚本生成的图片/GIF。

正式公开托管官方源时，需保留上述署名、许可证链接和内容包来源说明，并继续使用 HTTPS 与 SHA-256 清单。

## 测试素材

- **原创测试图片和 GIF**
  - `极光山脉.png`、`海面晨光.jpg`、`流光.gif`，以及自动化测试使用的 `sample-image-1.png`、`sample-image-2.jpg`、`sample-animation.gif`。
  - 由本项目脚本 `scripts/generate-stage2-samples.py` 原创生成，以 CC0 1.0 公共领域贡献发布（https://creativecommons.org/publicdomain/zero/1.0/）。
  - 仅作为导入流程和桌面播放的测试素材，不属于正式官方壁纸包。
- **Big Buck Bunny（10 秒测试片，H.264 MP4）**
  - 影片：© 2008 Blender Foundation / www.bigbuckbunny.org，CC BY 3.0（https://creativecommons.org/licenses/by/3.0/）。
  - 通过 Test-Videos.co.uk 提供的 H.264 MP4 转码文件获取（https://test-videos.co.uk/）；该站说明素材可免费下载和使用，与原作授权一致。
  - 交付包和仓库测试目录中的 `大雄兔-1080p.mp4`、`sample-video.mp4` 均为该测试片，仅用于验证，不属于正式壁纸内容包。
- **Big Buck Bunny（10 秒测试片，VP9 WebM，640×360）**
  - 原作授权同上（© 2008 Blender Foundation，CC BY 3.0）。
  - 从 Test-Videos.co.uk 的 VP9 WebM 转码获取：https://test-videos.co.uk/vids/bigbuckbunny/webm/vp9/360/Big_Buck_Bunny_360_10s_1MB.webm
  - 交付包和仓库测试目录中的 `大雄兔-轻量.webm`、`sample-video.webm` 均为该测试片，仅用于验证，不属于正式壁纸内容包。
- **4:3 缩放测试图片**
  - 交付包中的 `4x3-scale-test.jpg`（1200×900）；仓库源文件为 `test-assets/stage3/4x3-scale-test.jpg`。
  - 由本项目脚本 `scripts/generate-stage3-scale-sample.py` 使用 Pillow 原创绘制（渐变、边条、圆形和比例标记），以 CC0 1.0 公共领域贡献发布（https://creativecommons.org/publicdomain/zero/1.0/）。
  - 仅用于观察裁剪与缩放，不属于正式官方壁纸包。
- **4:3 MP4 测试视频**
  - 交付包中的 `4x3-video-test.mp4`（640×480，5 秒，30fps）来自 mp4.to 的免费测试样本页面：https://mp4.to/samples/mp4/ ，原文件为 `sample-640x480.mp4`，下载地址为 https://mp4.to/static/samples/mp4/sample-640x480.mp4 。
  - 该页面说明样本文件由程序生成，可免费用于个人、商业或教育等任何用途；本项目仅将其作为缩放/裁剪与调速验证用测试素材，不声称为本项目原创，也不将其视为正式壁纸内容。原始文件大小 179,698 字节，SHA-256 `58E898751C8C9A91895A7BF89E2D1A1F2601976FD957DD4F0442C2B69BA760C2`。
  - 仓库测试副本位于 `test-assets/stage3/sample-640x480.mp4`；交付包中已重命名为 `4x3-video-test.mp4`，内容未改动。

## 尚未包含

- 正式开源源码许可证文本和完整 LGPL/GPL 合规材料：计划在公开源码前补齐。
- 代码签名证书：当前阶段未购买，Windows 可能提示未知发布者。
