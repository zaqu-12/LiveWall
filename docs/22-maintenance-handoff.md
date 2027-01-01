# LiveWall 维护交接与续接指南

更新日期：2027-01-01

适用版本：LiveWall 1.0.0

这份文档用于在新对话、重启 DeepSeek Harness 或隔一段时间后继续修改 LiveWall。先读本文，再读 [第 5 阶段报告](20-stage-5-report.md) 和 [在线图库说明](21-online-gallery.md)。

## 1. 关闭对话后如何找回

- 重新打开 **DeepSeek Harness**。左侧会按工作区归类会话。
- 选择工作区 **AI**（目录 `E:\AI`），打开标题为 **“PC动态壁纸软件开发全流程梳理”** 的会话；这就是本次 LiveWall 开发对话。
- 侧栏顶部有 **“搜索会话”**，可以搜索 `LiveWall`、`在线图库` 或 `GitHub Pages`。
- 使用 Web UI 时，运行中的地址通常为 `http://127.0.0.1:4844`；该地址只在对应 DSH 进程运行时有效。关闭软件后重新打开桌面端即可恢复本机会话。
- 会话记录保存在本机 DSH 数据目录的 `sessions` 下；**不要删除工作区或会话**，删除后无法从本项目文档恢复聊天原文。

即使找不到原会话，也可以在 `E:\AI` 工作区新建对话，并发送：

> 请阅读 `docs/22-maintenance-handoff.md`、`docs/20-stage-5-report.md` 和 `docs/21-online-gallery.md`，确认当前状态后继续维护 LiveWall。

项目本身的源码、测试、文档、发布证据和提交历史都在 `E:\AI`，不依赖聊天记录才能继续。

## 2. 公开位置

- 公开仓库（GPL-3.0）：<https://github.com/zaqu-12/LiveWall>
- v1.0.0 Release：<https://github.com/zaqu-12/LiveWall/releases/tag/v1.0.0>
- GitHub Pages：<https://zaqu-12.github.io/LiveWall/>
- 发布页与 GitHub Pages 备用下载：<https://zaqu-12.github.io/LiveWall/release.html#pages-downloads>
- 在线图库清单：<https://zaqu-12.github.io/LiveWall/gallery.json>
- 发布文件 SHA-256：<https://github.com/zaqu-12/LiveWall/releases/download/v1.0.0/SHA256SUMS.txt>

Release 标签 `v1.0.0` 指向发布提交 `e846ace6449ebc9e1b49f2775ff779351889930e`；后续文档提交会让 `main` 前进，但不应改变该标签。GitHub Pages 当前部署包含提交 `985236b` 的备用下载镜像区块。

## 3. 当前交付状态

- 版本：**LiveWall 1.0.0**；最终安装版 `LiveWall.exe` SHA-256 `CD3B180B084A7A38A19AEC48177B162AEEE66B01CBB3B1E60105A7019D2A1FB3`（本机已安装到默认目录）。
- 安装包：`LiveWall-1.0.0-setup.exe`，40,579,434 字节，SHA-256 `a92d1e27cad1feaf0bfabbeefe9e4562176bc8fee7fa902f4a032a12499a84fe`，未签名。
- 便携 ZIP：67,272,244 字节，SHA-256 `fdf63e505ec718ab0e1f794fc0257d506941fa813c54a5c34f1d70e4e5c20c06`。
- GitHub Release 的三个资产与公开 Pages 备用直链均已完整下载并逐文件核对 SHA-256，结果一致。
- 自动回归：Stage 4 **87 项**、Stage 3 **64 项**、Stage 2 **68 项**、在线图库 **19 项**全部通过；最终应用 Release 构建 0 警告/0 错误。
- 最终安装版已从正式公网 Pages 验证：官方精选读取 3 个官方包/7 项；在线图库（当时 17 张，现已扩充至 119 张）成功下载、校验、导入、设为桌面。
- **范围限制**：Windows 11、多显示器、不同 DPI/GPU、真实休眠唤醒未真机验证；安装包未签名；2 小时长跑只在 FF7B 构建完成，最终 CD3B 未重复该长跑。
- 阶段 S5-12 的“用户最终验收”没有单独归档一句口头确认；后续追加需求（在线图库、公开下载、Pages 备用下载）均按用户明确指示完成。如需要正式的阶段验收结论，请向用户确认。

## 4. 本地开发与发布环境

- 工作区：`E:\AI`
- .NET SDK：`E:\AI\.tools\dotnet\dotnet.exe`（需设置 `DOTNET_ROOT`、`DOTNET_CLI_HOME`、`NUGET_PACKAGES`、`TEMP`/`TMP`、`APPDATA`/`LOCALAPPDATA` 到 `.tools` 下的隔离目录）
- Git：`E:\AI\.tools\MinGit\cmd\git.exe`（`HOME`/`USERPROFILE` 设为 `E:\AI\.tools\git-home`，`GIT_CONFIG_NOSYSTEM=1`）
- GitHub CLI：`E:\AI\.tools\gh\extracted\bin\gh.exe`（`GH_CONFIG_DIR=E:\AI\.tools\gh-config`）
- 安装器编译：`C:\Users\Bin\AppData\Local\Programs\InnoSetup6\ISCC.exe`
- 已安装的最终测试副本路径（UI 自动化测试用）：`C:\Users\Bin\AppData\Local\LiveWall\Stage4Test`；测试后请清理。

常用构建命令（在 `E:\AI` 下）：

```powershell
& 'E:\AI\.tools\dotnet\dotnet.exe' build 'E:\AI\src\LiveWall.App\LiveWall.App.csproj' -c Release --no-restore --nologo -v minimal
& 'E:\AI\.tools\dotnet\dotnet.exe' build 'E:\AI\tests\LiveWall.GalleryHarness\LiveWall.GalleryHarness.csproj' -c Release --no-restore --nologo -v minimal
& 'E:\AI\tests\LiveWall.GalleryHarness\bin\Release\net48\LiveWall.GalleryHarness.exe' "$env:TEMP\livewall-gallery-test" 'E:\AI\release-site'
```

四套回归与打包步骤见 [CONTRIBUTING.md](../CONTRIBUTING.md) 和 [发布手册](19-github-release-runbook.md)。

## 5. 更新在线图库（不需要重发安装包）

在线图库由 GitHub Pages 动态提供；已安装的 1.0.0 在打开“在线图库”时点击“刷新”或重启应用即可看到新内容。

1. 把有明确许可的 JPG/JPEG/PNG 放入 `release-assets/OpenGallery/nature/` 或 `cosmos/`。
2. 更新 [catalog.json](../release-assets/OpenGallery/catalog.json) 的标题、说明、许可、来源、作者，并同步更新 [CREDITS.md](../release-assets/OpenGallery/CREDITS.md)。
3. 运行：

   ```powershell
   python scripts/build-gallery.py
   powershell -ExecutionPolicy Bypass -File scripts/build-pages.ps1
   ```

4. 提交并推送 `main`，Pages 工作流会重新生成并部署，同时从 v1.0.0 Release 拉取并验证备用下载镜像。
5. 验证 `https://zaqu-12.github.io/LiveWall/gallery.json` 与应用内“在线图库”。

**当前图库**：2027-01-01 后续扩充后共 119 项，`scripts/build-gallery.py` 已支持 1–200 项和任意分类子目录；`scripts/build-pages.ps1` 与 `.github/workflows/pages.yml` 会复制 `release-assets/OpenGallery/` 下的全部图片分类目录；`GalleryHarness` 不再硬编码数量。新增图片统一转换为最长边不超过 2560 像素的 JPEG。应用校验本身支持最多 200 项、单图 ≤25 MB、JPG/JPEG/PNG。详见 [在线图库说明](21-online-gallery.md)。

## 6. GitHub 网络受限时的发布办法

2027-01-01 本机网络曾把 `github.com` 解析到不可达的 `20.6.7.17`；`api.github.com`、`raw.githubusercontent.com` 与 `zaqu-12.github.io` 正常。Git 推送可用：

```powershell
& 'E:\AI\.tools\MinGit\cmd\git.exe' -C 'E:\AI' -c http.curloptResolve=github.com:443:20.205.243.166 push origin main
```

边缘 IP 以后可能变化；若失效，先确认可用 IP 再替换，不要把 IP 写死到仓库。GitHub Release 大文件在本机曾出现整文件下载中途停滞，校验资产可用带 `Range` 的分块下载；不要因此把下载不稳定误认为文件损坏。不要把令牌打印到日志或提交。

发布页“本站直接下载”区块会通过 `scripts/pages-download-mirror.html` 插入；备用镜像文件在 Pages 工作流中从 **v1.0.0 Release** 拉取到 `release-site/downloads/`，该目录不进入 Git。**以后发布新版本时**，需要同步更新该区块中的版本/链接和工作流中下载的 Release 标签，否则页面仍会镜像 1.0.0。

## 7. 修改软件内容时的注意事项

- 先查看 `git status` 与 `git log --oneline -10`，不要覆盖用户未提交的改动。
- 只改在线图库内容时不必重打安装包；修改应用代码、安装器、打包用的 `docs/17`、`docs/18`、`THIRD-PARTY-NOTICES.md`、`src/LiveWall.App/OfficialFeed/` 文件则需要重新构建并按发布清单复验哈希。
- 不提交 `.tools/`、`logs/`、`artifacts/`、`release-site/downloads/`、`release-site/gallery/images/`、`bin/`、`obj/`、`pdb`、真实用户壁纸或令牌。
- Windows PowerShell 5.1 运行仓库脚本时使用 `powershell.exe -ExecutionPolicy Bypass -File ...`；不要给包含中文的 `.ps1` 源文件去掉 UTF-8 BOM（或像 `build-pages.ps1` 一样把中文内容放到 UTF-8 片段文件）。
- 测试或下载验证后清理临时目录；真实用户素材库位于 `C:\Users\Bin\AppData\Local\LiveWall`（默认 21 项，勿当作测试数据删除）。
