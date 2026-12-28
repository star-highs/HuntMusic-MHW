# 原作 v1.3.11 与双源测试版 5 对照

## rc.2 前置调整

逐项核对原作者的 B-兼容-SPL2.0.0-NET8至11.zip。winmm.dll、Default.bin 和 Bootstrapper 与本地相同。原样合入 SharpPluginLoader.runtimeconfig.json，其 SHA-256 为 `a5243122c5de2040c50640b40c68ad2dade26121a111b9dde5b72fe6b5ee3cef`。Core 保留已适配自动补药的 AR3 版本。

按微软的[运行时选择规则](https://learn.microsoft.com/en-us/dotnet/core/versions/selection)，Major 从 .NET 8 起选择兼容版本。8–11 是本分支的目标范围，配置本身没有硬编码上限。本机使用实际 x64 宿主验证了 8.0.23、10.0.3 和二者同装的解析结果。9 和 11 已做模拟检测测试，尚未验证真实宿主及游戏。

原作外包 SHA-256 为 `64415d036d6a4e9e00bc1b2d10b0ff09e4acd25baeb5212687871f03bf15f858`，双源测试版 5 整包为 `ca29413f2c0cc70162ffce7b92f1ecdedc298172059b708db8701d31d77f1ffb`。对照原作两种画幅的程序集、内嵌脚本、前置包和本地实际构建。下表中的“原作”指该版本，文件和函数名可在相应资源内查找。

| 方向 | 原作 | 本地基线 | 取舍与复测 |
| --- | --- | --- | --- |
| QQ 直播 | `res_qqmedia.install52` 处理同源子页、音频图和视频。播放页切歌重发音量 | `AudioBrowser10` 取账号页进程。跨页已按 `Audio10` 区分浏览与播放 | 合并。使用实际播放页进程，网页直放、回传切换、下一首重同步。运行 `audio13-test.cjs` 和 `test-switch-webview.ps1` |
| 音频保护 | `Stereo40`、`Pack45` 按峰值保护，区分异常、微弱与有效信号 | 老混音输出直接写浮点样本，已有混响和独立音量 | 合并。成对限幅，拦截异常包，检查欠载恢复及信号时效。运行 `test-audio13.cs`，游戏录音另验 |
| 卡歌 | `res_ui` 的加载与停滞看门逻辑处理超时、尾端漏报和一轮失败 | 一般播放、B 站重取和直播点歌各有失败路径 | 合并。按播放编号处理一次，先走已有重试和允许的换源。主动暂停、登录、单曲和联机跟随者不擅自跳歌。运行 `stall13-test.cjs` |
| 歌单和搜索 | `res_bridge` 按编号取详情，搜索手动续页 | `library.js` 已分批按序取详情，`find40` 自动取最多三页。队列独立于当前浏览页 | 保留本地，补缺行提示。检查中断加载、账号隔离和顺序，运行 `library-test.cjs`、`shelf-test.cjs` |
| 底栏和性能 | 歌词预留 26 像素，改进列表追加和画面复用 | 歌词隐藏会影响底栏，已有可见区绘制、节点复用和 `shown33` 同帧复用 | 合并固定占位。保留本地渲染和刷新频率，运行 `responsive-test.cjs`、`check.cjs`。未测游戏帧率 |
| 自动补药 | 前置 Core 和内包 Core 不同，后者全局停用 Quest Enter。World 出发后约 20 秒暂停绘制 | AR3 仅在发现 AutoReady 时让出入场和离场挂钩，按状态补发。启动前检查区域及渲染上下文 | 有冲突。沿用 AR3 和 `WorldStartup`，运行启动模拟与 `test-ar3.ps1`。不引入原作 Core |
| 画幅 | 两套安装文件中仅 Player、World 与说明不同。行为差异集中在 `PanelSize28`、`Viewport31` | 固定按 16∶9 布局 | 合并两套几何规则，优先复用有效投影。启动时参考游戏配置，缺少信息时按窗口推断。运行 `test-aspect.ps1`、`aspect-test.cjs` |
| 已有功能 | 原作两平台、右 Ctrl 和 Shift + F8 长按入口、独立平面歌词等 | 三平台、桌面只读、双源点歌、联机、混响、HUD 与八种歌词样式 | 保留本地入口与歌词方案，不移植整套界面或固定长按。新增可配置按键及首次选择。运行 `keys-test.cjs`、`wishes-test.cjs`、`hud-test.cjs` |

原作说明中的游戏音频信号代表本机返回通路。验证直播效果需要单独录制游戏进程，并检查回放内的声音、切歌和重音。
