# LiveWall（工作代号）

面向 Windows 10/11 x64 的免费开源动态壁纸软件。项目按阶段推进，每个阶段由用户验收后再进入下一阶段。第 1、2 阶段均已通过用户验收（2027-01-01）；**第 3 阶段“可日用核心闭环”已完成开发者验证并打包（版本 0.3.0），等待用户验收**。

> `LiveWall` 是工作代号，正式名称在核心功能稳定后确定。许可证尚未最终确定，当前倾向 GPL-3.0；公开发布前会补全许可证和第三方声明。

## 当前状态

- 需求基线已确认（2027-01-01）。
- 技术路线：C# + .NET Framework 4.8 + WPF；视频使用 LibVLCSharp/LibVLC；本地数据库使用 SQLite；素材库、播放列表和设置都只保存在本机。
- 第 1 阶段：可行性原型已通过用户验收，用户确认“第 1 阶段通过，内存目标按 ≤550MB 校准”。长跑 10 分钟、桌面层、资源管理器重启恢复和清理均已验证。
- 第 2 阶段：已通过用户验收（用户反馈“第 2 阶段通过”）。已实现五种格式导入复制、去重、缩略图与元数据、素材库与详情界面、图片/GIF/视频主屏播放、播放列表管理、深色/浅色/跟随系统主题、托盘隐藏、单实例唤回和本地持久化。
- 第 2 阶段性能实测（托盘隐藏、1080p/60fps 视频、3 分钟采样）：整机 CPU 平均 0.53%，GPU 视频解码平均 12.6%，工作集平均 546.3 MB，满足校准后的平均 ≤550 MB 目标；内存余量约 3.7 MB，后续需继续关注。
- 第 3 阶段：开发者验证完成，等待用户验收。已新增按显示器保存和分配壁纸、显示器页面、适应/填充/拉伸、视频与 GIF 0.25×—3.00× 调速、按间隔和每日时刻的播放列表轮换（顺序/随机）、全屏自动暂停（仅受影响显示器/全部）、手动暂停/继续/停止、托盘操作、当前用户开机自启动与隐藏启动、启动恢复。界面与版本更新为 0.3.0。
- 第 3 阶段性能实测（最终候选构建、托盘隐藏、1080p 视频、3 分钟采样）：整机 CPU 平均 0.462%，GPU 视频解码平均 12.7%，工作集平均 544.5 MB（开始 546.1、最大 549.1、结束 548.0 MB），满足平均 ≤550 MB 目标，平均余量 5.5 MB。GIF 1×/2× 另做 6 秒补充采样，整机 CPU 约 2.0%/4.1%。
- 本机为单屏 Windows 10；真实多显示器、Windows 11、不同 DPI/GPU 与真实系统托盘菜单点击仍需用户或后续真机补测，未标记为真机已验证。
- 源码暂不公开。

## 文档

- [V1 需求基线](docs/01-requirements-baseline.md)
- [全流程路线图](docs/02-roadmap.md)
- [第 1 阶段验收标准](docs/03-stage-1-acceptance.md)
- [第 1 阶段验收报告](docs/04-stage-1-report.md)
- [第 1 阶段运行说明](docs/05-run-instructions.md)
- [第 1 阶段证据索引](docs/evidence/stage-1/README.md)
- [第 2 阶段界面与信息架构设计（已确认）](docs/06-stage-2-ui-design.md)
- [第 2 阶段验收标准](docs/07-stage-2-acceptance.md)
- [第 2 阶段验收报告](docs/08-stage-2-report.md)
- [第 2 阶段运行与人工验收说明](docs/09-stage-2-run-instructions.md)
- [第 2 阶段证据索引](docs/evidence/stage-2/README.md)
- [第 3 阶段验收标准](docs/10-stage-3-acceptance.md)
- [第 3 阶段验收报告](docs/11-stage-3-report.md)
- [第 3 阶段运行与人工验收说明](docs/12-stage-3-run-instructions.md)
- [第 3 阶段证据索引](docs/evidence/stage-3/README.md)
- [第三方组件与素材说明](THIRD-PARTY-NOTICES.md)

界面设计源文件与预览图位于 `docs/design/stage2/`，包含深色/浅色壁纸库、播放列表、设置页和对应的 HTML/CSS。

## 立即试用（第 3 阶段）

1. 解压 `artifacts/stage3/LiveWall-Stage3-win64.zip`，或打开项目中的 `artifacts/stage3/LiveWall-Stage3-win64`。
2. 双击 `LiveWall.exe`。无需安装或管理员权限。
3. 点击“导入壁纸”，选择 `Samples` 中的七个示例文件（5 个第 2 阶段示例、4:3 图片与 4:3 视频）；也可以把本地文件或受支持的文件夹拖入窗口。
4. 选择卡片，在“应用到”选择目标显示器，再点击“设为壁纸”。在“显示器”页面设置裁剪/缩放、速度、播放列表和轮换；在“设置”页面调整全屏自动暂停与开机自启动。详细步骤与人工验收清单见 [第 3 阶段运行说明](docs/12-stage-3-run-instructions.md)。

## 本阶段交付

- 应用源码：`src/LiveWall.App/`
- 数据核心：`src/LiveWall.Core/`
- 自动化测试：`tests/LiveWall.Stage3Harness/`（规则与持久化）；`tests/LiveWall.Stage2Harness/`（第 2 阶段回归）；`tests/LiveWall.FullscreenProbe/`（仅开发测试的全屏窗口探针）
- 普通权限可直接运行的交付文件夹：`artifacts/stage3/LiveWall-Stage3-win64/`
- 可复制分发的压缩包：`artifacts/stage3/LiveWall-Stage3-win64.zip`
- 构建、样例与性能测量脚本：`scripts/`
- 全部证据：`docs/evidence/stage-3/`

第 1 阶段的原型源码 `src/LiveWall.Prototype/`、文档和 `artifacts/stage1/` 保持保留，供对照和回归。

## 第 3 阶段范围外

真实多显示器/Windows 11/不同 DPI 真机验收、官方精选包、在线更新检查、安装包、代码签名和正式许可证文本。侧边栏“官方精选”仍为“即将推出”。多显示器逻辑已由规则测试覆盖，但不能替代真实硬件验收。

## 目录规划

- `src/`：应用与数据核心源码，以及第 1 阶段原型
- `tests/`：自动化测试
- `assets/`：保留给图标和正式素材
- `docs/`：需求、设计、验收、报告和证据
- `scripts/`：样例生成、图标生成、构建和性能测量
- `artifacts/`：本机生成的阶段交付包（不纳入 Git）

## 本机验证环境

Windows 10 专业版 22H2、Intel Core i3-12100、Intel UHD Graphics 730、单显示器 1920×1080。Windows 11 与多显示器暂无真机，发布前需补测；未实测的能力不会标记为“已验证”。
