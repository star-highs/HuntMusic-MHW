# 从源码构建弦月听风 MHW

在 Windows x64 的项目根目录打开 PowerShell 7，使用普通用户权限。完整检出仓库即可构建，无需旧 Git 标签、历史安装包、游戏目录或音乐账号。玩家安装请看 [README](README.md)。

## 环境和固定输入

构建需要 x64 .NET 8 运行时、Windows 自带的 .NET Framework 4.8 和 WinRT 元数据，以及命令行可用的 Python 3.10 以上版本。校验及测试还需要 Node.js、Microsoft Edge 和 WebView2 Runtime。开发环境使用 Python 3.12.10、.NET 8.0.23、Node.js 24.16.0。脚本自动选择本机最高的 8.0.x 运行时。

[固定输入清单](vendor/manifest.json)列出 19 个文件和 Player 的 12 个内嵌资源，逐项记录 SHA-256。

- `vendor/coop8` 保存联机版 8 的 Player 反编译源码和两份程序集。构建从原 Player 读取界面、平台桥接与图像，从原 World 提取字形，并核对程序集标识和公开接口。两份旧 DLL 只参与构建与校验。
- `vendor/runtime` 保存本分支沿用的启动器、联机组件、SPL 2.0.0 前置、AR3 兼容核心、WebView2 组件与许可文件。打包按清单取件，保留原字节。
- `vendor/.gitattributes` 禁用这些输入的换行转换。请保留整个目录结构。构建生成的 C#、网页资源和测试数据都放在 `dev/bin`。

首次运行时，[准备脚本](tools/prepare_local.py)从 NuGet 获取以下两个工具包，下载后先核对 SHA-256 再提取。已下载的包缓存在 `dev/bin/packages`。离线构建时可在联网电脑上下载表中的原始文件，按表中名称放入 `local/inputs`，也支持仅把扩展名改为 `.zip`。

| 原始 NuGet 包 | SHA-256 |
| --- | --- |
| [microsoft.net.compilers.toolset.4.12.0.nupkg](https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/4.12.0/microsoft.net.compilers.toolset.4.12.0.nupkg) | `fe24ef31a6ffcb7c49383d2fd362763dee291ad9b9d98cc0c19ef80203b99ebc` |
| [mono.cecil.0.11.6.nupkg](https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.6/mono.cecil.0.11.6.nupkg) | `d2a23832aaa948ba9a01acc42b5726e34c5f995958f1b30d45c0e7c70b3a72d5` |

## 编译和回归

按顺序执行。某项失败时先检查第一条错误，再继续后面的步骤。若脚本报告缓存与清单不符，可将 `dev/bin` 改名备份后重新构建。

```powershell
pwsh -NoProfile -File dev/build.ps1
pwsh -NoProfile -File dev/verify.ps1
pwsh -NoProfile -File dev/test.ps1
pwsh -NoProfile -File dev/test-ar3.ps1
```

- `build.ps1` 根据 [prepare.py](dev/prepare.py) 的顺序生成 Player 和 World，编译桌面客户端助手。工作文件在 `dev/bin/release`。请修改 `dev` 下的构建输入，直接修改 `dev/bin` 中的生成文件会在下次构建时丢失。
- `verify.ps1` 比对程序集接口、依赖与资源，检查 JavaScript 语法及平台桥接改动。需要单独核对 Player 基线时，可依次执行 `build.ps1 -Stock` 和 `verify.ps1 -Stock`。
- `test.ps1` 执行离线测试并从本次编译的 DLL 导出三端页面。画幅测试覆盖普通屏、超宽屏、上下和左右黑边、面板边界、HUD 四角与世界歌词投影。可在主测试通过后用 `pwsh -NoProfile -File dev/test-aspect.ps1` 单独复查。
- `test-ar3.ps1` 先检查实际 AR3 核心能否编译执行，再在隔离副本中模拟地图、猎人状态和任务事件。兼容测试不需要安装自动补药。

## 界面和 WebView2

若本机尚未安装 Playwright，可先执行 `npm install --no-save --no-package-lock playwright`。下列测试使用本机 Edge 和上一步从 DLL 导出的页面。

```powershell
foreach ($test in 'library-switch-test','shelf-test','responsive-test','check','wishes-test','hud-test','client-art-test','stall13-test','keys-test','aspect-test','update13-test','bili-pages-test') {
    node "dev/$test.cjs"
    if ($LASTEXITCODE) { throw $test }
}
pwsh -NoProfile -File dev/test-guide13.ps1
pwsh -NoProfile -File dev/test-switch-webview.ps1
```

切页集成测试在独立 WebView2 配置目录中使用静音 WAV 检查播放时钟。画幅测试的示例截图保存在 `dev/bin/*-21x9.png`。实际直播录制、多人同步和游戏内超宽屏仍需在对应设备上验收。

## 打包与更新

打包需要 .NET Framework 4.7 Targeting Pack 的引用程序集。打包时独立编译 WinForms 启动检查器，将整包其余 23 件的 SHA-256 编入资源。Full 为 24 件，Update 为 7 件。校验时会运行 LuaEngine、.NET 8–11、故障事件测试，并解压整包核对 19 组模拟安装目录。工具运行只依赖 Windows 的 .NET Framework 4.7 或更高的 4.x 版本。

```powershell
python -X utf8 dev/package-release.py
pwsh -NoProfile -File dev/test-update.ps1
```

发布前核对版本、文件清单和压缩包 SHA-256，使用打包脚本生成的文件。保留 `dev/bin` 与 `local` 在本机，避免把开发缓存和账号目录带入安装包。

在另一份干净检出中把 VERSION 改为 1.4.0，重新构建并打包。用 `pwsh -NoProfile -File dev/test-update.ps1 -StableFixture <1.4.0 的 Update ZIP 路径>` 可让测试程序额外处理真实二进制和本地模拟的发行元数据。该测试不访问网络。请先关闭实际游戏和模拟宿主。

可选的 `pwsh -NoProfile -File dev/test-updater-host.ps1` 用独立测试进程模拟游戏宿主，匿名访问 GitHub，只检查版本。私有期预期返回 404，对应界面中的私有提示。遇到网络错误或限流会单独报错。公开后请改用正式发行源断言。

### 指定电脑的 rc.1 试用入口

完成 rc.2 Full 验证后，在已登录 GitHub CLI 的测试电脑上执行 `pwsh -NoProfile -File dev/trial/build.ps1`，可生成一次性的两文件覆盖包。脚本只将本机 gh.exe 与目标 Full 的 SHA-256 写入独立的试用程序。它使用 PRIVATE_TRIAL 编译选项和单独的版本源，限定从 rc.1 更新到本仓库 rc.2 预发布。常规发行包不包含试用入口或私有下载能力。重编前先保留旧试用包，避免覆盖原测试记录。
