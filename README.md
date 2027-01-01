# LiveWall（工作代号）

面向 Windows 10/11 x64 的免费开源动态壁纸软件。项目按阶段推进，每个阶段由用户验收后再进入下一阶段。第 1 阶段已通过用户验收（2027-01-01）；当前进入 **第 2 阶段：素材库与界面骨架**，正在确认信息架构和界面草图。

> `LiveWall` 是工作代号，正式名称在核心功能稳定后确定。许可证尚未最终确定；公开发布前会补全许可证和第三方声明。

## 当前状态

- 需求基线已确认（2027-01-01）。
- 技术路线：C# + .NET Framework 4.8 + WPF；视频播放采用 LibVLCSharp/LibVLC；壁纸默认静音。
- 第 1 阶段开发者验证完成：桌面图标后方循环播放、窗口层级、资源管理器重启自动恢复、停止/退出清理、原壁纸恢复和性能基线均已实测。
- 性能实测：1080p/60fps 测试片下，整机 CPU 平均 0.59%、GPU 视频解码平均约 12.5%，工作集平均 504.8 MB；内存目标已按用户确认校准为 **工作集平均 ≤ 550 MB**。
- 第 1 阶段：开发者验证与用户验收均已通过（用户反馈：“第 1 阶段通过，内存目标按 ≤550MB 校准”）。
- 源码暂不公开。

## 文档

- [V1 需求基线](docs/01-requirements-baseline.md)
- [全流程路线图](docs/02-roadmap.md)
- [第 1 阶段验收标准](docs/03-stage-1-acceptance.md)
- [第 1 阶段验收报告](docs/04-stage-1-report.md)
- [第 1 阶段运行说明](docs/05-run-instructions.md)
- [第 1 阶段证据索引](docs/evidence/stage-1/README.md)
- [第 2 阶段界面与信息架构设计（待确认）](docs/06-stage-2-ui-design.md)
- [第三方组件与素材说明](THIRD-PARTY-NOTICES.md)

第 2 阶段界面草图：`docs/design/stage2/`，包含深色/浅色壁纸库、播放列表和设置页预览图，以及对应的 HTML/CSS 源文件。

## 立即试用

运行 `artifacts/stage1/LiveWall-Prototype-win64/LiveWall.Prototype.exe`（或解压同名 ZIP 后运行）。程序会自动选中测试短片；点击“开始壁纸”后主窗口缩到托盘。详细步骤和人工验收清单见 [运行说明](docs/05-run-instructions.md)。

## 本阶段交付

- 最小原型源码：`src/LiveWall.Prototype/`
- 普通权限可直接运行的交付文件夹：`artifacts/stage1/LiveWall-Prototype-win64/`
- 可复制分发的压缩包：`artifacts/stage1/LiveWall-Prototype-win64.zip`
- 构建/测量脚本：`scripts/`
- 全部证据：`docs/evidence/stage-1/`

## 目录规划

- `src/`：应用源码与阶段原型
- `tests/`：自动化测试
- `assets/`：图标、样例素材及其来源说明（只放允许分发的素材）
- `docs/`：需求、设计、验收和发布文档
- `scripts/`：构建、测试、打包和性能测量脚本

## 本机验证环境

Windows 10 专业版 22H2、Intel Core i3-12100、Intel UHD Graphics 730、单显示器 1920×1080。Windows 11 与多显示器暂无真机，发布前需由朋友补测；未实测的能力不会标记为“已验证”。
