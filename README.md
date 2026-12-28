# 弦月听风 MHW · 联机增强版

## ⚠ 启动失败、黑屏或闪退？先运行「弦月听风-启动检查.exe」

**退出游戏，双击游戏根目录的「弦月听风-启动检查.exe」。如果仍无法解决，请把检查报告、闪退时间和复现步骤反馈给[本仓库作者 star-highs](https://github.com/star-highs/HuntMusic-MHW/issues/new)。** 私有测试期间若打不开反馈页面，请通过收到测试包的渠道联系作者。

1. 放在 MonsterHunterWorld.exe 旁时会自动检查。也可单独解压运行，点「选择游戏文件」选中 MonsterHunterWorld.exe。工具只读检查，不会启动游戏、修改文件或自动上传。
2. **装过 LuaEngine 请重点检查。** 若提示冲突，先备份，再临时停用 LuaEngine 及依赖它的模组，通过 Steam 重试。手动安装可将 nativePC\plugins\LuaEngine.dll 移到游戏目录外保留。只改成 LuaEngine.bak.dll 仍可能被加载。不要删除脚本或存档。
3. 按报告建议处理后点「重新检查」。仍闪退可勾选「附上近 24 小时 MHW 故障事件」，再点「复制报告」或「保存报告」。发送前请核对内容，无需发送登录信息、存档或整个日志目录。

在《怪物猎人：世界 / 冰原》内浏览网易云音乐、QQ 音乐和哔哩哔哩，切换平台时保留当前播放、暂停状态和队列。支持个人与弹幕双源点歌、一起听、混响、曲目 HUD、世界歌词，也可以只跟随网易云 Windows 客户端。

基于 **-白芷香-** 的[《弦月听风》](https://www.bilibili.com/video/BV1T4UyzVEC2/)经许可继续开发。本分支从联机版和双源测试版 5 延续，合入原作 v1.3.11 的部分改进，使用独立版本号。感谢原作者提供播放器、歌词渲染、联机功能和兼容修订。

## 安装

准备 Windows x64、**.NET 8、9、10、11 中任一完整的 x64 桌面运行时**、[WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) 和适配当前游戏版本的 [Stracker’s Loader](https://www.nexusmods.com/monsterhunterworld/mods/1982)。首次安装推荐在[微软 .NET 10 下载页](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)选择「.NET 桌面运行时」下的 Windows x64。无需装齐四个版本。整包沿用原作者的跨主版本配置和本分支的 AR3 自动补药兼容核心，不要混装多套 SPL。

从 [Releases](https://github.com/star-highs/HuntMusic-MHW/releases) 取文件名带 **Full** 的 ZIP。两个画幅共用一包。退出游戏并备份将要覆盖的同名文件，尤其是已有的 winmm.dll 和 Loader 目录。其他 Mod 使用不同版本的共享前置时，先确认兼容性。

**正在参加 rc.1 → rc.2 菜单更新测试的用户，请先保留 rc.1。** 按[私有更新测试说明](docs/UPDATE.md#私有更新测试)安装专用入口后，在「设置」点「一键更新」。提前安装 rc.2 整包会跳过本次测试。

- **手动安装**　把 ZIP 根层的 winmm.dll、nativePC 和弦月听风-启动检查.exe 放到 MonsterHunterWorld.exe 旁边。已有测试版 5 或 rc.1 时备份再覆盖同名文件，保留 HuntMusicData、自动补药和 BetterINQ。旧启动前检查版的 HuntMusicStart.exe 只检测 .NET 8，请直接从 Steam 启动游戏。
- **模组管理器**　停用旧音乐包及重复的 SPL，导入整包，确认同时部署了根目录文件与 nativePC。若管理器只部署 nativePC，需手动放置 winmm.dll 和启动检查程序。管理器重新部署可能恢复旧文件，更新后请同步换成新版整包。
- **回退**　完全退出游戏。管理器停用新版并恢复原配置。手动安装按备份恢复同名文件，移除仅新版引入的文件。不要删除整个 nativePC 或播放器数据目录。

## 第一次使用

进入据点等可玩场景后等待渲染稳定，播放器会自动打开。点「保存并开始使用」接受 Home，或点当前按键，再按 Ctrl + M 等组合并保存。没有快捷键配置的老用户也会看到一次。以后点顶部「设置」可重绑，按 Esc 可取消本次录入。

| 操作 | 默认快捷键 | 配置名 |
| --- | --- | --- |
| 打开或收起 | Home | Menu |
| 上一首、下一首 | Ctrl + Alt + ← / → | Previous、Next |
| 增大、减小音量 | Ctrl + Alt + ↑ / ↓，可长按 | VolumeUp、VolumeDown |
| 曲目 HUD | Ctrl + Alt + H | 固定 |
| 客户端歌词提前、延后 50 毫秒 | Ctrl + Alt + 逗号 / 句点 | 固定 |

设置内保存立即生效。手工修改请退出游戏，编辑游戏目录 HuntMusicData 下当前 Windows 用户 SID 子目录里的 **Hotkeys.ini**。游戏在系统盘或目录不可写时，用 %LOCALAPPDATA%\HuntMusic\MHW\Hotkeys.ini。每行如 Menu=Ctrl+M，支持 F1–F7、F9–F24、字母、数字、方向键、Insert、PageUp 和 Ctrl、Alt、Shift 组合。F8 留给游戏观赏模式，含 F8 的组合也不可绑定。重复、保留或无效键会提示重新选择。删掉这个 INI 后重启即可恢复引导。客户端模式由客户端控制切歌和音量。

## 播放和直播

登录哔哩哔哩后，在左栏打开「历史记录」或「稍后再看」。历史按最近观看顺序显示普通视频，按 BV 号和分集去重。点多分集记录时从看过的那一集开头播放。每次最多取 90 条，点「加载更早」继续，最多显示 3000 条。列表只读，不会清空或移除站内记录。直播时请留意历史标题也会显示在画面中。收起菜单或切换平台后，需再次点击才会显示历史记录。

点歌台在网易云和 B 站间匹配歌名、歌手及版本。置信度不足时点「选版本」。QQ 音乐走单平台。切页只换浏览内容，直接点曲名才改变播放来源。联机时请使用同版，跟随者由带歌玩家控制队列。混响暂不支持收听队友的 QQ 音乐。

在内置平台点左栏「网页直放」切到「游戏输出」，即可将音频回传游戏。再次点击可切回。直播伴侣只选择 MonsterHunterWorld.exe 作为这一路音源。先降低试听音量，录制十几秒，中途切歌再听回放。「有信号」表示本机写出了有效采样。暂停时可显示等待，播放中持续微弱或异常时可关闭回传、改采网页声音。避免重复采集桌面和游戏。只读客户端要单独采集客户端音频。登录前请隐藏桌面捕获。

## 一键更新与恢复

打开「设置」可以看到当前版本。「检查版本」只查询版本。直接点「一键更新」会检查 GitHub 最新稳定版、下载并校验。看到「已准备好」后，正常保存并完全退出游戏，等 HuntMusicUpdater.exe 结束再重开。在设置中核对版本和安装结果。首次从测试版 5 升级用 Full，Update 留给更新器。

更新器只替换自有的 7 个文件，保留登录、歌单、热键、HUD、SPL 和其他 Mod。它不会修改管理器里的源包。若管理器会在启动时重新部署，请同步导入新版 Full。测试仓库保持私有期间，匿名检查会提示私有或暂无稳定版。候选版不进入稳定更新通道。

安装失败会尝试自动恢复。若出现「自动回滚失败」，请退出游戏和管理器。游戏目录下 .HuntMusicUpdates 里的 pending.txt 记录本次子目录名。将该子目录 backup 下的 nativePC 按原路径复制回游戏目录，用同级 backup.sha256 逐项核对。确认 7 件都一致后将 pending.txt 和 result.txt 改名留存。若备份不全，请重新安装上一版 Full。详见[更新与回退](docs/UPDATE.md)。

## 常见问题

- 日志出现 0x80008083，先检查 hostfxr.dll 和 DOTNET_ROOT_X64 指向。出现 0x80008096，检查桌面及基础运行时是否配套，以及 SPL 的 SharpPluginLoader.runtimeconfig.json 是否被旧版覆盖。修复后完全退出并重开 Steam，再看新日志时间。
- 据点没有自动弹窗，查看上述日志是否加载 Core 和 HuntMusicWorld。核对游戏前台、当前快捷键与 INI 路径。独占全屏可能挡住独立登录窗口。
- 21∶9 会根据游戏画幅配置、窗口和有效投影调整。切换分辨率后等待布局刷新。反馈偏移时请注明游戏分辨率、画幅、黑边和窗口模式。
- 遇到无进度或不可播，顺序模式会先走适用的重试，再尝试下一首。整轮失败或登录失效时请检查账号和网络，重新选择曲目。主动暂停和单曲循环会留在当前曲目。
- 同装自动补药时，加载日志中的 [HM-AR3] AutoReady loaded 表示兼容路径已启用。出发、读图和重开期间可能暂时隐藏绘制。

## 版本与致谢

见[构建说明](BUILD.md)、[合并对照](docs/MERGE.md)和[验收清单](docs/TEST.md)。版本标签使用 v主版本.次版本.修订号，候选版追加 -rc.N。安装前可用 PowerShell 的 Get-FileHash -Algorithm SHA256 比对发布页校验清单。

感谢 [SharpPluginLoader](https://github.com/Fexty12573/SharpPluginLoader) 和 [Better-IN-Q](https://github.com/goldenplums2003/Better-IN-Q) 项目。保留原作及各依赖的权利和许可。SPL 的 MIT 声明位于 Loader/SharpPluginLoader-LICENSE.txt，WebView2 声明见 HuntMusicMod/LICENSE.txt。[Make Me a Hanzi](https://github.com/skishore/makemeahanzi) 的文鼎字形笔画数据按 HuntMusicMod/ARPHICPL.TXT 分发，详见随包说明。
