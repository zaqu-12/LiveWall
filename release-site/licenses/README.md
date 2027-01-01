# LiveWall 许可证与第三方组件对应关系

LiveWall 主体源代码（包括 `src/LiveWall.App`、`src/LiveWall.Core`、本项目自有的测试、脚本、文档与原创素材）按 **GNU GPL v3.0** 发布，完整文本见仓库根目录 [LICENSE](../LICENSE)。

本目录保存分发的第三方运行时组件所使用的许可证文本。第三方组件仍归其各自作者所有：

| 组件 | 用途 | 许可证 | 本项目提供/链接 |
|---|---|---|---|
| LibVLCSharp 3.10.2、LibVLCSharp.WinForms 3.10.2 | 在 .NET 中调用 LibVLC | LGPL-2.1-only | [LGPL-2.1.txt](LGPL-2.1.txt)；项目：https://code.videolan.org/videolan/LibVLCSharp |
| libVLC / libvlccore 3.0.24 | 视频解码与输出 | LGPL-2.0-or-later | [LGPL-2.0.txt](LGPL-2.0.txt)；源码：https://code.videolan.org/videolan/vlc |
| VideoLAN.LibVLC.Windows 3.0.24 的插件 | 视频解码、渲染、解复用等 | 各插件单独许可；部分为 GPLv3-or-later 或其他许可证 | https://code.videolan.org/videolan/vlc ，以对应插件源码中的许可为准 |
| System.Data.SQLite.Core 1.0.119 | 本地素材库数据库 | public domain（System.Data.SQLite 及 SQLite） | https://system.data.sqlite.org/ |
| .NET Framework 4.8 / WPF / Windows Forms / System.Net.Http / System.IO.Compression | 运行平台与基础类库 | Microsoft 组件许可；未重新分发运行框架 | 由目标 Windows 系统提供 |

交付包内的 `LibVLCSharp*.dll`、`System.Data.SQLite.dll`、`x64/SQLite.Interop.dll` 和 `libvlc/win-x64` 是上述 NuGet 包的未修改运行文件。第三方源代码可直接从对应项目获取；LiveWall 不修改这些第三方二进制。

应用图标、官方精选中的原创图片/GIF 及测试素材的授权说明见 [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)。`open-animation-bunny` 中的《大雄兔》片段为 CC BY 3.0，署名保留在官方清单、应用界面和发布页面中。

如发现本目录与交付的第三方版本或许可证不一致，请以对应版本上游的许可证文本为准，并向项目报告以便修正。
