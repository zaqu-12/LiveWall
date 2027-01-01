# 第三方组件与素材说明（第 1 阶段）

本项目主体源代码的许可证尚未最终确定，计划在公开源码前完成选择（当前倾向 GPL-3.0）。以下为第 1 阶段原型使用的第三方组件和测试素材。第 1 阶段交付包仅用于当前用户测试，不是正式公开发行版。

## 运行时组件

- **LibVLCSharp 3.10.2 / LibVLCSharp.WinForms 3.10.2**
  - 项目：https://code.videolan.org/videolan/LibVLCSharp
  - 许可证：GNU Lesser General Public License v2.1 only（LGPL-2.1-only）
- **VideoLAN.LibVLC.Windows 3.0.24（libVLC 3.0.24）**
  - 项目：https://www.videolan.org/vlc/ ，源码：https://code.videolan.org/videolan/vlc
  - libVLC / libvlccore：LGPL v2.0 或更高版本；部分插件使用 GPLv3 或更高版本等更严格的许可证。
  - 交付包中包含 libVLC 运行库及插件；正式公开分发前需补齐许可证文本、第三方声明，并最终确认主体许可证（当前建议 GPL-3.0）。
- **.NET Framework 4.8 / WPF / Windows Forms**
  - 微软 Windows 组件，未重新分发运行框架。

## 开发期工具（不随交付包分发）

- .NET SDK 10.0.405（仅用于构建面向 .NET Framework 4.8 的项目）
- MinGit 2.56.1.2（本地版本管理）
- Windows / .NET Framework 4.8 引用程序集

## 测试素材

- **Big Buck Bunny（10 秒测试片）**：© 2008 Blender Foundation / www.bigbuckbunny.org，CC BY 3.0（https://creativecommons.org/licenses/by/3.0/）。通过 Test-Videos.co.uk 提供的 H.264 MP4 转码文件获取；该站说明素材可免费下载和使用，与原作授权一致（https://test-videos.co.uk/）。测试片仅用于第 1 阶段验证，不属于正式壁纸内容包。

## 尚未包含

- 正式开源源码许可证文本和完整 LGPL/GPL 合规材料：计划在公开源码前补齐。
- 代码签名证书：第 1 阶段未购买，Windows 可能提示未知发布者。
