# GitHub 公开发布操作手册（LiveWall 1.0.0）

本手册记录把已准备好的 LiveWall 源码、静态官方源、GitHub Pages 与 Releases 正式公开的操作顺序。**任何公开推送、仓库可见性变更或 Release 发布前，必须得到项目所有者明确确认。** 不在对话、命令参数或提交中写入 GitHub 密码、PAT、令牌或验证码。

## 1. 前置条件

1. 项目所有者拥有 GitHub 账号，并已在本机浏览器登录。
2. 已创建一个名为 `LiveWall` 的 **Public** 仓库（空仓库即可；不要预先创建 README/.gitignore/LICENSE，避免与本地首次推送冲突）。
3. 本机能够把 Git 提交推送到该仓库。可选方式：
   - 安装并登录 **GitHub Desktop**，用浏览器 OAuth 授权；或在 GitHub Desktop 中添加本地仓库 `E:\AI` 并通过其界面发布。
   - 或安装 Git for Windows/Git Credential Manager 并完成浏览器登录，然后使用命令行 `git push`。
   - 不建议把个人访问令牌写入 remote URL、脚本或仓库文件。
4. 项目所有者确认：正式发布 1.0.0、同步公开 GPL-3.0 源码、GitHub 仓库为 Public、接受首版未签名及 Windows 11/多显示器未真机验证的已知限制。

## 2. 本地待发布内容

- 主分支：源码、测试、文档、许可证、`release-assets/Samples`、`tests/fixtures`、`installer/`、`scripts/`。
- `release-site/`：由 `scripts/build-pages.ps1` 生成，包含 `index.html`、`release.html`、`feed.json`、官方包/封面、`LICENSE`、`licenses/`、`THIRD-PARTY-NOTICES.md` 与 `RELEASE-NOTES.md`；两个页面都会插入 `scripts/pages-download-mirror.html` 的“本站直接下载”区块。
- 在线图库：`release-assets/OpenGallery/`（当前 119 张静态图片，分类目录 `nature/`、`cosmos/`、`anime/`、`guofeng/`、`scifi/`、`mechanical/`、`people/`、`landscape/`，以及 `catalog.json`、`CREDITS.md`）、`gallery-site/gallery.json` 与缩略图、`scripts/build-gallery.py`；完整图片只进入 Pages 构建产物 `release-site/gallery/images/`（不入 Git，Pages 工作流会从 `release-assets/OpenGallery` 复制全部目录），**不进入安装包**。Pages 还提供 `OPEN-GALLERY-CREDITS.md`。
- `.github/workflows/pages.yml`：在 `main` 分支推送 `release-site/**` 后通过 GitHub Actions 部署 Pages；部署前还会从已发布的 `v1.0.0` Release 下载安装包、便携 ZIP 与 `SHA256SUMS.txt` 到 `release-site/downloads/`（不入 Git），并逐文件核对大小与 SHA-256 后再上传。
- `src/LiveWall.App/OfficialFeed/official-source.txt`：正式发布前写入公开静态源地址，例如 `https://<owner>.github.io/LiveWall/feed.json`。
- `artifacts/stage5/`（本机生成，不入 Git）：`LiveWall-1.0.0-setup.exe`、`LiveWall-1.0.0-win64.zip`、便携目录与 `SHA256SUMS.txt`。

## 3. 配置正式静态源地址

在正式公开前，将仓库中 `src/LiveWall.App/OfficialFeed/official-source.txt` 的非注释行设置为 Pages 地址。仓库名是 `LiveWall` 时：

```text
https://<owner>.github.io/LiveWall/feed.json
```

不能确认用户名时使用占位符，不要发布带占位符的构建。设置后：

1. 将同一内容同步到已构建应用的输出目录 `src\LiveWall.App\bin\Release\net48\OfficialFeed\official-source.txt`（只改数据文件，不必因该文件重新编译 exe）。
2. 运行 `python scripts/build-gallery.py` 及 `scripts/build-pages.ps1` 重建 `release-site/`，确认 `index.html`、`release.html`、`gallery.json`，且缩略图与完整图片数量与清单条目一致（当前 119 张）并存在链接脚本；两个页面应含 `id="pages-downloads"` 与 `downloads/` 三条直链。完整镜像文件由 Pages 工作流从 Release 拉取，本地构建不需要也不应提交这些二进制。
3. 运行 `scripts/build-release.ps1 -Version 1.0.0` 重建便携包、安装包和校验清单。
4. 在干净测试数据上以最终安装版验证默认更新源指向该 HTTPS feed，并在断网时回退内置目录。

## 4. 首次推送源码

由项目所有者在已确认的 GitHub 仓库中操作；推送到 Public 仓库即公开源码。

```powershell
cd E:\AI
git remote add origin https://github.com/<owner>/LiveWall.git
git branch -M main
git push -u origin main
```

使用 GitHub Desktop 时：File → Add local repository → 选择 `E:\AI`；确认仓库为 Public、分支 `main`；点击 Publish repository。不要在公开前把私人日志、凭据或用户素材加入工作树。

推送后检查：

- GitHub 网页可见 GPL-3.0 `LICENSE`、README、CONTRIBUTING、SECURITY、`licenses/`、`THIRD-PARTY-NOTICES.md`。
- 不包含 `.tools/`、`logs/`、`artifacts/`、`test-assets/`、`bin/`、`obj/`、凭据、令牌或个人文件；历史阶段文档中的 `E:\AI` 与测试用户目录是已验收的开发测试环境记录，不代表程序安装位置或运行要求。
- 新公开仓库默认分支为 `main`，源码可见。

## 5. 启用 GitHub Pages

1. 打开仓库 Settings → Pages。
2. Build and deployment → Source 选择 **GitHub Actions**。
3. 确认 Actions 已允许运行；`.github/workflows/pages.yml` 会在 `main` 推送后自动部署 `release-site`。
4. 等待 workflow 成功，记录 Pages URL：`https://<owner>.github.io/LiveWall/`。
5. 公网实测：
   - `https://<owner>.github.io/LiveWall/feed.json` 返回 200、schemaVersion 1、app.latestVersion 1.0.0、3 个官方包；
   - `https://<owner>.github.io/LiveWall/release.html` 在浏览器显示发布页，下载/源码按钮指向 `https://github.com/<owner>/LiveWall/releases/latest` 和仓库；
   - 官方包 ZIP/封面 SHA-256 与 `release-site/feed.json` 一致。
   - `https://<owner>.github.io/LiveWall/gallery.json` 返回 200、条目数与清单一致（当前 119）；`gallery/thumbs/` 与 `gallery/images/` 可访问，图片大小与 SHA-256 与清单一致；`OPEN-GALLERY-CREDITS.md` 可访问。
   - `https://<owner>.github.io/LiveWall/release.html#pages-downloads` 显示“本站直接下载”区块；`downloads/LiveWall-1.0.0-setup.exe`、`downloads/LiveWall-1.0.0-win64.zip`、`downloads/SHA256SUMS.txt` 返回 200，大小与 SHA-256 与 Release 资产一致。Actions 中的 “Include direct-download mirrors from v1.0.0 Release” 与 “Verify direct-download mirrors” 必须成功。

如果组织/账号限制 Actions，改用仓库 Pages 的 branch 部署并把 `release-site` 发布为站点根目录；不要使用 `docs/` 作为站点根，因为其中包含开发证据与内部过程文档。

## 6. 发布 GitHub Release

1. 在 GitHub 仓库 Releases → Draft a new release。
2. Tag 填 `v1.0.0`，标题 `LiveWall 1.0.0`，发布说明使用 `docs/17-release-notes-1.0.0.md` 的内容。
3. 上传最终构建资产（必须来自使用正式 `official-source.txt` 重新打包的同一批文件）：
   - `LiveWall-1.0.0-setup.exe`
   - `LiveWall-1.0.0-win64.zip`
   - `SHA256SUMS.txt`
4. 首版为预发布还是正式 Latest：用户验收/最终确认后再设为 Latest；未确认前可保存草稿，不公开。
5. 发布后实测公网下载并核对 `SHA256SUMS.txt`。

不使用自动静默安装；更新检查只跳转到 GitHub Pages 发布页。

## 7. 端到端公网验收清单

- [ ] `https://github.com/<owner>/LiveWall` 为 Public，许可证、README、源码可见。
- [ ] GitHub Pages 公网 URL、feed、release 页、官方包和封面可访问，哈希一致；`gallery.json` 与当前全部图片/缩略图（当前 119 张）可访问且哈希一致，`OPEN-GALLERY-CREDITS.md` 可访问。
- [ ] GitHub Pages 备用下载区块可用：首页/发布页含三条 `downloads/` 直链，安装包、便携 ZIP 与校验清单 HTTP 200 且大小/SHA-256 与 Release 资产一致。
- [ ] Release 中安装包、便携 ZIP 与 `SHA256SUMS.txt` 可下载且哈希匹配。
- [ ] 从 Release 安装/运行最终 1.0.0，关于页面显示 1.0.0，首版警告/已知限制明示。
- [ ] 默认官方源读取 Pages 的 `feed.json`：应显示“LiveWall 官方在线源”、3 个官方包，程序 1.0.0 与目录中的最新版本/说明一致；
- [ ] 断开网络/停用外网后官方页可回退内置目录；官方包可离线重装。
- [ ] 安装版“在线图库”显示当前全部条目（当前 119 张）的缩略图；“下载并设为桌面”成功下载、校验、入库并生效，“仅下载到壁纸库”只导入不切换桌面；安装包体积保持在约 40 MB 量级且不包含这些图片。
- [ ] 安装/升级/卸载与用户数据保留、自启动清理复核。
- [ ] 没有密码、令牌、真实用户素材或未授权素材进入公开仓库/Release；测试证据仅记录项目自有测试素材。

## 8. 回滚

- Release 资产未通过验证：在 GitHub 删除/设为草稿该 Release，修正后重新打包；不要覆盖已有 tag 的资产而不更新校验清单。
- Pages 部署异常：在 Actions 中回退到上一个成功部署或修复 workflow；本地 `release-site` 保持不变更易恢复。
- 仓库误公开了敏感内容：立即停止发布、撤销凭据、清理历史并评估影响；不要只删除最新提交而保留历史泄漏。
