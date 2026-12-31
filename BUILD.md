# 从源码构建弦月听风 MHW

在 Windows x64 的项目根目录打开 PowerShell 7，使用普通用户权限。完整检出仓库即可构建，无需旧 Git 标签、历史安装包、游戏目录或音乐账号。玩家安装请看 [README](README.md)。

## 环境和固定输入

构建需要 x64 .NET 8 运行时、Windows 自带的 .NET Framework 4.8 和 WinRT 元数据，以及命令行可用的 Python 3.10 以上版本。校验及测试还需要 Node.js、Microsoft Edge 和 WebView2 Runtime。开发环境使用 Python 3.12.10、.NET 8.0.23、Node.js 24.16.0。脚本自动选择本机最高的 8.0.x 运行时。

[固定输入清单](vendor/manifest.json)列出 19 个文件和 Player 的 12 个内嵌资源，逐项记录 SHA-256。

- `vendor/coop8` 保存联机版 8 的 Player 反编译源码和两份程序集。构建从原 Player 读取界面、平台桥接与图像，从原 World 提取字形，并核对程序集标识和公开接口。两份旧 DLL 只参与构建与校验。
- `vendor/runtime` 保存本分支的启动器、联机组件、基于 SPL 2.0.0 的原生加载器、AR3 兼容核心、WebView2 组件与许可文件。打包按清单取件，保留原字节。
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

## 卡顿记录与离线分析

[轻量监测说明](docs/卡顿监测.md)列出开关、触发条件和数字字段。拿到反馈文件后可以直接执行下面的命令。分析只需 Python，保持原日志不变。加 `--json` 可输出数字明细。

```powershell
python -B -X utf8 dev/stutter-report.py "D:\反馈\一次卡顿.log"
```

修改监测器后，在完成主构建及回归的隔离副本里运行以下检查。前三项覆盖 World、双 CLR 通信和进程资源归属。最后一项使用本机 WebView2，模拟 2K 菜单开关，并在计时结束后加入一次停顿，输出到 `dev/bin/perf/monitorExample` 内的独立配置目录。每次用新的测试名，在没有运行游戏时再测。

```powershell
pwsh -NoProfile -File dev/test-perf-world.ps1
pwsh -NoProfile -File dev/test-stutter.ps1
pwsh -NoProfile -File dev/test-light-resources.ps1 -WebViewDirectory dev/bin/release/nativePC/HuntMusicMod
pwsh -NoProfile -File dev/test-perf.ps1 -Name monitorExample -Scene opening -Count 5 -Qhd -Light -ProbeStall
```

基准脚本平时关闭采样。`-Light` 模拟 Full 默认值，`-Trace` 开启详细的 `perf` CSV，两者互斥。`-Qhd` 使用 2560×1440 客户区与 1920×1080 镜像。渲染线程加载截图的独立实验见[纹理实测](dev/native/纹理实测.md)。

## 打包与更新

打包需要 .NET Framework 4.7 Targeting Pack。Full 为 24 件，Update 为 7 件。脚本单独编译 x64 启动检查器，校验其余 23 件。其中 22 件按原始 SHA-256 核验，`winmm.dll` 单独核对加载器内容和检查器指纹。清单中两者均保留完整文件 SHA-256。覆盖 LuaEngine、.NET 8–11、故障事件、15 条安装流程及 33 组实际检查程序场景。检查器仅依赖 Windows 的 .NET Framework 4.7 或更高的 4.x 版本。

原样复现本版时直接使用固定的 `vendor/runtime/winmm.dll`。修改版本、打包文件、随包文字、检查器或原生代码后，先完成上面的构建，再按[原生构建说明](dev/native/README.md)测试并生成一对相互核验的文件。任何差异导致检查器指纹过期时，打包步骤会拒绝产出。修改源码后仅运行播放器与歌词测试不需要原生工具链。

```powershell
python -X utf8 dev/package-release.py
python -X utf8 dev/package-release.py --verify
pwsh -NoProfile -File dev/test-update.ps1
```

发布前核对版本、文件清单和压缩包 SHA-256，使用打包脚本生成的文件。保留 `dev/bin` 与 `local` 在本机，避免把开发缓存和账号目录带入安装包。

以下为可选回归。前三项使用本地保存的 v1.4.0 正式包。升级测试前请关闭实际游戏和模拟宿主。第三项调用实际 v1.4.0 更新器，在独立目录验证正式版七个文件的备份、替换和状态。候选版则先检查更新器确实拒绝，再手工覆盖七件并检查回退。脚本另测用完整包升级和还原，分别在覆盖前、覆盖后和还原后运行对应版本的检查器。若有独立构建的本地稳定版本号测试包，另加 `--stable-fixture <七件 ZIP 路径>` 验证旧更新器的备份、替换和状态记录。正式版须按实际版本编译。

```powershell
pwsh -NoProfile -File dev/test-lyric-compat.ps1 -Full140 release/v1.4.0/HuntMusic-MHW-v1.4.0-Full.zip -MeasureDraw
pwsh -NoProfile -File dev/test-update.ps1 -StableFixture release/v1.4.0/HuntMusic-MHW-v1.4.0-Update.zip
python -X utf8 dev/test-release-mix.py
pwsh -NoProfile -File dev/test-gpu141.ps1
```

GPU 校验需要可用的 D3D11 硬件和 WDDM 性能计数器。测试进程自行创建设备，只采自身和其建立的子进程。计数器不可用的机器仍可运行播放器。WebView2 的静音基准、常驻压力测试和实机 CSV 汇总见[性能对照](docs/性能对照.md)。跨版本互通和八主题绘制测试见[范围跟随验证](docs/范围跟随验证.md)。

[离线查看页](dev/perf-view.html)可直接打开。要生成带数字示例的独立副本，先在非系统盘的工作区用本次 Player 录制一小段隔离测试。每次换一个未用过的测试名。导出器只接受同一构建下的测试宿主输出。查看器测试需要 Playwright 和 Edge。

```powershell
pwsh -NoProfile -File dev/test-perf.ps1 -Name menuExample -Scene menu -Count 4 -Trace
python -X utf8 dev/export-perf-view.py dev/bin/perf/menuExample dev/bin/卡顿查看.html
node dev/test-perf-view.cjs dev/bin/卡顿查看.html
```

若 QQ 切歌时界面偶发长间隔，可以在实验室脚本上加 `-Timeline`。它只给本地测试宿主打时间标记，按场景写出 `timeline.csv`。下例不用音乐账号。加 `-Baseline` 可对照 v1.4.0，每轮换一个测试名。

```powershell
pwsh -NoProfile -File dev/test-perf.ps1 -Name qqTiming -Scene qq -Count 24 -Timeline
python -X utf8 dev/test-perf-timeline.py dev/bin/perf/qqTiming --json dev/bin/qqTiming.json
pwsh -NoProfile -File dev/test-perf.ps1 -Name qqAuto -Scene qq-auto -Count 20 -Timeline
python -X utf8 dev/test-perf-timeline.py dev/bin/perf/qqAuto --json dev/bin/qqAuto.json
```

`qq` 分别测不预热、主动准备下一首和连续改队列。`qq-auto` 让真实播放器按播放进度自行预热，等下一首就绪后再切。每次检查预热静音、切到的目标页和音频元素的播放进度，以及退下来的页面是否已释放或静音且清空了媒体。两种场景分别做对照。

汇总中的 `bind` 和 `preview` 是同步调用时长，不包括返回后的异步工作。对超过 33.3 毫秒的界面回调间隔，`untilPost` 是从上次回调到读取线程准备投递的时间，`untilDispatch` 是从准备投递到界面回调的时间。`overlap` 记录同时出现的命令及网页事件。同一间隔可含多项，不能相加或据此单独认定原因。

正式版发布后，执行 `pwsh -NoProfile -File dev/test-updater-host.ps1`。隔离宿主会匿名访问 GitHub，检查当前版本是否已是最新或可更新，不安装文件。网络错误和限流会单独报错。dev/trial 仅用于复现早期候选版测试，正式版无需 GitHub CLI 或登录凭据。
