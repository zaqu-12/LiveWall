# 第三方组件与素材说明（LiveWall 1.0.0）

LiveWall 主体源代码采用 **GNU General Public License v3.0（GPL-3.0）**，完整许可证文本见仓库根目录 [LICENSE](LICENSE)。第三方组件与素材继续归其各自作者所有，并按下述许可证分发。本说明随 LiveWall 安装包、便携版与源码仓库一并提供。

## 运行时组件

- **LibVLCSharp 3.10.2 / LibVLCSharp.WinForms 3.10.2**
  - 项目：https://code.videolan.org/videolan/LibVLCSharp
  - 许可证：GNU Lesser General Public License v2.1 only（LGPL-2.1-only）；文本见 [licenses/LGPL-2.1.txt](licenses/LGPL-2.1.txt)。
- **VideoLAN.LibVLC.Windows 3.0.24（libVLC 3.0.24）**
  - 项目：https://www.videolan.org/vlc/ ，源码：https://code.videolan.org/videolan/vlc
  - libVLC / libvlccore：LGPL v2.0 或更高版本，文本见 [licenses/LGPL-2.0.txt](licenses/LGPL-2.0.txt)；部分插件使用 GPLv3 或更高版本等更严格的许可证，具体以 VLC 源码树中的对应插件许可为准。
  - 交付包中包含未修改的 x64 libVLC 运行库及插件；对应源码由 VideoLAN 按上述链接公开提供，LiveWall 不修改这些二进制文件。
- **System.Data.SQLite.Core 1.0.119**
  - 项目：https://system.data.sqlite.org/
  - 许可证：System.Data.SQLite 由作者贡献至公共领域（public domain）；SQLite 本身亦为公共领域。
- **.NET Framework 4.8 / WPF / Windows Forms / System.Net.Http / System.IO.Compression**
  - 微软 Windows 组件，未重新分发运行框架。

官方精选下载使用 .NET Framework 自带的 `System.Net.Http`，ZIP 与哈希校验使用框架自带的 `System.IO.Compression` 和 `System.Security.Cryptography`。

许可证文本和组件对应关系汇总见 [licenses/README.md](licenses/README.md)。

## 开发期工具（不随交付包分发）

- .NET SDK 10.0.405（仅用于构建面向 .NET Framework 4.8 的项目）
- MinGit 2.56.1.2（本地版本管理）
- Inno Setup 6.7.4（仅用于制作安装包；免费安装构建工具，不随程序分发）
- Windows / .NET Framework 4.8 引用程序集
- Microsoft Edge 无界面模式（仅用于把界面设计稿渲染为 PNG）
- Pillow（仅用于生成原创测试图片、GIF 和应用图标）

## 应用图标

- LiveWall 应用图标由本项目使用 Pillow 原创绘制，不含第三方图形素材。

## 官方精选内容包

- **原创官方壁纸包 `originals-horizons`（山海晨昏）与 `originals-motion`（流光夜色）**
  - 包含极光山脉、海面晨光、晨雾山谷三张 1920×1080 图片，以及流光、霓虹潮汐两张 960×540 GIF；封面由同一原创画面生成。
  - 由本项目脚本 `scripts/generate-stage4-feed.py` 使用 Pillow 程序化绘制，以 CC0 1.0 公共领域贡献发布（https://creativecommons.org/publicdomain/zero/1.0/）。
  - 这些图像、GIF、封面与 `OfficialFeed/feed.json` 属于正式官方精选目录的初始内容包，仍由本项目原创，不包含第三方图像素材。
- **官方精选包 `open-animation-bunny`（开源动画：大雄兔）**
  - 包含 10 秒 H.264 MP4 与 10 秒 VP9 WebM 两段片段，分别对应仓库测试夹具 `tests/fixtures/stage2/sample-video.mp4`、`sample-video.webm` 以及交付 `Samples` 中的中文命名副本。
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
  - 仓库测试夹具 `tests/fixtures/stage2/sample-video.mp4`、交付包 `Samples/大雄兔-1080p.mp4` 与本机测试目录中的 `sample-video.mp4` 均为该测试片，仅用于验证与官方精选包，不属于正式独立发行内容。
- **Big Buck Bunny（10 秒测试片，VP9 WebM，640×360）**
  - 原作授权同上（© 2008 Blender Foundation，CC BY 3.0）。
  - 从 Test-Videos.co.uk 的 VP9 WebM 转码获取：https://test-videos.co.uk/vids/bigbuckbunny/webm/vp9/360/Big_Buck_Bunny_360_10s_1MB.webm
  - 仓库测试夹具 `tests/fixtures/stage2/sample-video.webm`、交付包 `Samples/大雄兔-轻量.webm` 与本机测试目录中的 `sample-video.webm` 均为该测试片，仅用于验证与官方精选包，不属于正式独立发行内容。
- **4:3 缩放测试图片**
  - 交付包中的 `4x3-scale-test.jpg`（1200×900）；由脚本生成到本机 `test-assets/stage3/4x3-scale-test.jpg`（该测试目录不纳入源码仓库）。
  - 由本项目脚本 `scripts/generate-stage3-scale-sample.py` 使用 Pillow 原创绘制（渐变、边条、圆形和比例标记），以 CC0 1.0 公共领域贡献发布（https://creativecommons.org/publicdomain/zero/1.0/）。
  - 仅用于观察裁剪与缩放，不属于正式官方壁纸包。
- **4:3 MP4 测试视频**
  - 交付包中的 `4x3-video-test.mp4`（640×480，5 秒，30fps）来自 mp4.to 的免费测试样本页面：https://mp4.to/samples/mp4/ ，原文件为 `sample-640x480.mp4`，下载地址为 https://mp4.to/static/samples/mp4/sample-640x480.mp4 。
  - 该页面说明样本文件由程序生成，可免费用于个人、商业或教育等任何用途；本项目仅将其作为缩放/裁剪与调速验证用测试素材，不声称为本项目原创，也不将其视为正式壁纸内容。原始文件大小 179,698 字节，SHA-256 `58E898751C8C9A91895A7BF89E2D1A1F2601976FD957DD4F0442C2B69BA760C2`。
  - 本机测试副本位于 `test-assets/stage3/sample-640x480.mp4`（不纳入源码仓库）；交付包中已重命名为 `4x3-video-test.mp4`，内容未改动。

## 在线图库素材（按需下载，不随安装包分发）

- `release-assets/OpenGallery/` 以及 GitHub Pages `gallery/` 中提供 **17 张静态壁纸**；它们不包含在应用安装包或便携 ZIP 中，应用只在用户点击下载或设为桌面时按需获取。
- **10 张 Wikimedia Commons 摄影**：9 张为 CC0 1.0，1 张（`薄雾池塘`）为 Public Domain；每张的作者、许可与来源页见 `release-assets/OpenGallery/CREDITS.md`。
- **6 张 NASA Image and Video Library / NASA JSC 图像**：按 NASA 媒体使用指南提供，属于公有领域，署名 NASA/JSC。NASA 不背书本项目。
- **1 张詹姆斯·韦布空间望远镜图像**（`宇宙悬崖`，船底座星云 NGC 3324）：署名 **NASA, ESA, CSA, STScI**，按 NASA/STScI 要求保留署名。
- 所有在线图库图片按需等比缩放到最大宽度 3840 像素（`宇宙悬崖` 保留 2000×1158 PNG），处理方式与逐项来源见上述 CREDITS 文件；应用内每张卡片同时显示标题、许可、来源与作者。
- 在线图库不包含动态 WebM；`太阳耀斑三波段` WebM 仅存在于维护者本机个人素材库，随软件分发的内容中没有该文件。
- 如果另行复制、打包或再分发这些图片，请保留本说明与 CREDITS 中的署名和许可信息。

## 代码签名与发布说明

- 首版未购买代码签名证书，安装包和程序未签名，Windows 可能提示“未知发布者”；发布页提供 SHA-256 校验值。
- GPL-3.0 主程序许可证文本、LGPL 文本、第三方组件/素材声明已随仓库与交付包提供；公开源码发布时保留这些文件。
