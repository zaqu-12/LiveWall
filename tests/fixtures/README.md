# 测试夹具

`tests/fixtures/stage2` 保存 Stage 2/3/4 自动回归使用的固定文件，确保从公开仓库克隆后不需要维护者本机的 `test-assets` 目录即可运行测试。

| 文件 | 来源 | 许可 |
|---|---|---|
| `sample-image-1.png`、`sample-image-2.jpg`、`sample-animation.gif` | 本项目 `scripts/generate-stage2-samples.py` 原创生成 | CC0 1.0 |
| `sample-video.mp4` | Big Buck Bunny 10 秒 H.264 片段，经 Test-Videos.co.uk 获取 | CC BY 3.0，© 2008 Blender Foundation |
| `sample-video.webm` | Big Buck Bunny 10 秒 VP9 片段，经 Test-Videos.co.uk 获取 | CC BY 3.0，© 2008 Blender Foundation |

这些文件仅用于自动测试和官方精选示例包的构建；完整署名与来源见仓库根目录 [THIRD-PARTY-NOTICES.md](../../THIRD-PARTY-NOTICES.md)。

`Stage4Harness` 不读取这些夹具，而是在测试数据目录内自行生成小型图片、封面和 ZIP；`Stage2Harness` 默认读取本目录（也可显式传入夹具目录）。
