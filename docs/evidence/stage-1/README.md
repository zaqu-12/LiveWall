# 第 1 阶段证据索引

本目录为第 1 阶段原型验收证据。证据画面包含当前测试电脑的桌面图标和本地路径，仅供本项目内部验收；公开仓库或正式发布前应移除、裁剪或脱敏。

## 截图

| 文件 | 内容 |
|---|---|
| `desktop-playing-a.png` | 开始播放后的桌面，Big Buck Bunny 视频位于桌面图标后方 |
| `desktop-playing-b.png` | 约 1.4 秒后的第二帧，与 A 帧画面内容不同，证明视频正在播放 |
| `window-overlay-crop.png` | 资源管理器窗口覆盖在壁纸上方；为保护个人文件夹信息，仅保留不敏感的右侧裁剪区域 |
| `after-explorer-restart.png` | 资源管理器重启并自动恢复后，视频重新显示在图标后方 |
| `main-window-playing.png` | 原型的“正在播放”控制窗口界面 |
| `desktop-after-exit.png` | 退出原型后，原 Windows 壁纸恢复显示 |

## 日志与文本

| 文件 | 内容 |
|---|---|
| `performance-summary.txt` | 3 分钟性能采样摘要 |
| `performance-samples.csv` | 性能采样原始数据（30 个样本） |
| `prototype-session.log` | 原型从 08:18 到最终退出测试的完整日志，包含中间失败与修复后的成功记录 |
| `desktop-hit-test.txt` | 最小化遮挡窗口后，在桌面 6 个坐标调用的窗口命中测试；全部命中资源管理器的 `SysListView32` 图标视图 |
| `test-media.md` | 测试短片的来源、属性和授权 |

## 记录方式说明

本次环境中的 CUA 窗口截图接口对所有窗口都返回 `WINDOW_CHANGED`，无法取得可用截图。因此桌面和窗口画面改由本机 GDI 截屏获取；最小化遮挡窗口期间完成证据截图后立即恢复。原始覆盖截图中包含个人文件夹导航信息，已在裁剪并验证后删除；未将包含敏感内容的原始画面保留在本目录。
