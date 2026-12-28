# 弦月听风 MHW · 联机增强版

在《怪物猎人：世界 / 冰原》内浏览网易云音乐、QQ 音乐和哔哩哔哩，切换平台时保留当前播放、暂停状态和队列。支持个人与弹幕双源点歌、一起听、混响、曲目 HUD、世界歌词，也可以只跟随网易云 Windows 客户端。

基于 **-白芷香-** 的[《弦月听风》](https://www.bilibili.com/video/BV1T4UyzVEC2/)经许可继续开发。本分支从联机版和双源测试版 5 延续，合入原作 v1.3.11 的部分改进，使用独立版本号。感谢原作者提供播放器、歌词渲染、联机功能和兼容修订。

## 安装

先准备 Windows x64、[.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)、[WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) 和适配当前游戏版本的 [Stracker’s Loader](https://www.nexusmods.com/monsterhunterworld/mods/1982)。使用无边框窗口便于显示登录和引导。整包已带 SPL 2.0.0 的 AR3 兼容前置，不要混装其他 SPL、重复的播放器或旧兼容补丁。

从 [Releases](https://github.com/star-highs/HuntMusic-MHW/releases) 取文件名带 **Full** 的 ZIP。两个画幅共用一包。退出游戏并备份将要覆盖的同名文件，尤其是已有的 winmm.dll 和 Loader 目录。其他 Mod 使用不同版本的共享前置时，先确认兼容性。

- **手动安装**　把 ZIP 根层的 winmm.dll 和 nativePC 放在 MonsterHunterWorld.exe 旁边。已有测试版 5 时覆盖同名文件即可。保留 HuntMusicData、自动补药和 BetterINQ。
- **模组管理器**　停用旧音乐包及重复的 SPL，导入整包，确认同时部署了根目录文件与 nativePC。若管理器只部署 nativePC，需手动放置 winmm.dll。管理器重新部署可能恢复旧文件，更新后请同步换成新版整包。
- **回退**　完全退出游戏。管理器停用新版并恢复原配置。手动安装按备份恢复同名文件，移除仅新版引入的文件。不要删除整个 nativePC 或播放器数据目录。

## 第一次使用

进入据点等可玩场景后等待渲染稳定，播放器会自动打开。点「保存并开始使用」接受 Home，或点当前按键，再按 F8、Ctrl + M 等组合并保存。没有快捷键配置的老用户也会看到一次。以后点顶部「设置」可重绑，按 Esc 可取消本次录入。

| 操作 | 默认快捷键 | 配置名 |
| --- | --- | --- |
| 打开或收起 | Home | Menu |
| 上一首、下一首 | Ctrl + Alt + ← / → | Previous、Next |
| 增大、减小音量 | Ctrl + Alt + ↑ / ↓，可长按 | VolumeUp、VolumeDown |
| 曲目 HUD | Ctrl + Alt + H | 固定 |
| 客户端歌词提前、延后 50 毫秒 | Ctrl + Alt + 逗号 / 句点 | 固定 |

设置内保存立即生效。手工修改请退出游戏，编辑游戏目录 HuntMusicData 下当前 Windows 用户 SID 子目录里的 **Hotkeys.ini**。游戏在系统盘或目录不可写时，用 %LOCALAPPDATA%\HuntMusic\MHW\Hotkeys.ini。每行如 Menu=Ctrl+M，支持 F1–F7、F9–F24、字母、数字、方向键、Insert、PageUp 和 Ctrl、Alt、Shift 组合。F8 留给游戏观赏模式，含 F8 的组合也不可绑定。重复、保留或无效键会提示重新选择。删掉这个 INI 后重启即可恢复引导。客户端模式由客户端控制切歌和音量。

## 播放和直播

点歌台在网易云和 B 站间匹配歌名、歌手及版本。置信度不足时点「选版本」。QQ 音乐走单平台。切页只换浏览内容，直接点曲名才改变播放来源。联机时请使用同版，跟随者由带歌玩家控制队列。混响暂不支持收听队友的 QQ 音乐。

在内置平台开启游戏音频回传后，在直播伴侣只选择 MonsterHunterWorld.exe 作为这一路音源。先降低试听音量，录制十几秒，中途切歌再听回放。「有信号」表示本机写出了有效采样。暂停时可显示等待，播放中持续微弱或异常时可关闭回传、改采网页声音。避免重复采集桌面和游戏。只读客户端要单独采集客户端音频。登录前请隐藏桌面捕获。

## 常见问题

- 进游戏前黑屏退出，检查 nativePC\plugins\CSharp\Loader\SharpPluginLoader.log。出现 Failed to get hostfxr path 或 0x80008083 时修复 .NET 8 桌面运行时 x64，完全退出并重开 Steam。
- 据点没有自动弹窗，查看上述日志是否加载 Core 和 HuntMusicWorld。核对游戏前台、当前快捷键与 INI 路径。独占全屏可能挡住独立登录窗口。
- 21∶9 会根据游戏画幅配置、窗口和有效投影调整。切换分辨率后等待布局刷新。反馈偏移时请注明游戏分辨率、画幅、黑边和窗口模式。
- 遇到无进度或不可播，顺序模式会先走适用的重试，再尝试下一首。整轮失败或登录失效时请检查账号和网络，重新选择曲目。主动暂停和单曲循环会留在当前曲目。
- 同装自动补药时，加载日志中的 [HM-AR3] AutoReady loaded 表示兼容路径已启用。出发、读图和重开期间可能暂时隐藏绘制。

## 版本与致谢

见[构建说明](BUILD.md)、[合并对照](docs/MERGE.md)和[验收清单](docs/TEST.md)。版本标签使用 v主版本.次版本.修订号，候选版追加 -rc.N。安装前可用 PowerShell 的 Get-FileHash -Algorithm SHA256 比对发布页校验清单。

感谢 [SharpPluginLoader](https://github.com/Fexty12573/SharpPluginLoader) 和 [Better-IN-Q](https://github.com/goldenplums2003/Better-IN-Q) 项目。保留原作及各依赖的权利和许可。SPL 的 MIT 声明位于 Loader/SharpPluginLoader-LICENSE.txt，WebView2 声明见 HuntMusicMod/LICENSE.txt。[Make Me a Hanzi](https://github.com/skishore/makemeahanzi) 的文鼎字形笔画数据按 HuntMusicMod/ARPHICPL.TXT 分发，详见随包说明。
