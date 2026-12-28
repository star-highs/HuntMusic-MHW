# 弦月听风 MHW · 联机增强版

在《怪物猎人：世界 / 冰原》里听歌、看歌词，和队友一起点歌。支持网易云音乐、QQ 音乐和哔哩哔哩，也可以跟随网易云 Windows 客户端播放。

## 特别感谢原作者 **-白芷香-**

**-白芷香-** 创作了《弦月听风》，让猎人们能在狩猎途中听歌、在游戏场景中看到歌词，也能和队友一起分享喜欢的音乐。感谢原作者为播放器、世界歌词和联机功能投入的心血，以及对联机增强版继续开发的授权与支持。

欢迎到哔哩哔哩观看 [**《弦月听风》原作介绍**](https://www.bilibili.com/video/BV1T4UyzVEC2/)，支持原作者。联机增强版由本仓库独立维护，使用单独的版本号。

## 安装

1. **准备环境**　Windows x64 需要 [Stracker’s Loader](https://www.nexusmods.com/monsterhunterworld/mods/1982)、[WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) 和 [.NET 桌面运行时 x64](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)。.NET 8 至 11 装一个即可，首次安装推荐 10。
2. **下载整包**　从[最新正式版](https://github.com/star-highs/HuntMusic-MHW/releases/latest)下载文件名带 **Full** 的 ZIP。16∶9 和 21∶9 共用一包，已含 SPL 前置。
3. **解压并启动**　退出游戏，备份同名文件，把 ZIP 里的 `nativePC`、`winmm.dll` 和 `弦月听风-启动检查.exe` 放到 `MonsterHunterWorld.exe` 旁。进入据点后按提示保存菜单键，默认 **Home**，没有 Home 键可选 **Ctrl + M**。

使用模组管理器时，停用旧音乐包和重复的 SPL，再导入 Full。若只部署了 `nativePC`，请手动补上根目录的两个文件。升级时保留 `HuntMusicData`。

## ⚠ 启动失败、黑屏或闪退？先运行「弦月听风-启动检查.exe」

**退出游戏，双击游戏根目录的启动检查程序。** 放在其他位置时，点「选择游戏文件」并选中 `MonsterHunterWorld.exe`。程序只读检查，不会自动上传报告。

- **装过 LuaEngine**　若提示冲突，先备份，再临时停用 LuaEngine 和依赖它的模组，通过 Steam 重试。手动安装可将 `nativePC\plugins\LuaEngine.dll` 暂时移到游戏目录外。保留脚本和存档。
- **仍然无法启动**　勾选「附上近 24 小时 MHW 故障事件」，点「复制报告」或「保存报告」，将报告、闪退时间和复现步骤[反馈给仓库作者 star-highs](https://github.com/star-highs/HuntMusic-MHW/issues/new)。提交前请遮挡个人信息，无需发送登录信息或整个日志目录。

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

在菜单的「设置」中点击 **一键更新**。看到「已准备好」后，正常保存并退出游戏。等 HuntMusicUpdater.exe 结束再启动，在设置中核对新版本。只想查看版本时点「检查版本」即可。

更新器通过 GitHub 下载最新正式版，校验后备份并替换播放器文件，保留账号、歌单、热键和其他 Mod。共享前置和独立启动检查程序随 Full 整包更新。使用管理器时请同步更换源包，以免下次部署覆盖新版。

安装失败会自动尝试恢复。若提示「自动回滚失败」，请先退出游戏和管理器，按[更新与回退说明](docs/UPDATE.md)恢复备份。

## 常见问题

- 日志出现 0x80008083，先检查 hostfxr.dll 和 DOTNET_ROOT_X64 指向。出现 0x80008096，检查桌面及基础运行时是否配套，以及 SPL 的 SharpPluginLoader.runtimeconfig.json 是否被旧版覆盖。修复后完全退出并重开 Steam，再看新日志时间。
- 据点没有自动弹窗，查看 `nativePC\plugins\CSharp\Loader\SharpPluginLoader.log` 是否加载 Core 和 HuntMusicWorld。核对游戏前台、当前快捷键与 INI 路径。独占全屏可能挡住独立登录窗口。
- 21∶9 会根据游戏画幅配置、窗口和有效投影调整。切换分辨率后等待布局刷新。反馈偏移时请注明游戏分辨率、画幅、黑边和窗口模式。
- 遇到无进度或不可播，顺序模式会先走适用的重试，再尝试下一首。整轮失败或登录失效时请检查账号和网络，重新选择曲目。主动暂停和单曲循环会留在当前曲目。
- 同装自动补药时，加载日志中的 [HM-AR3] AutoReady loaded 表示兼容路径已启用。出发、读图和重开期间可能暂时隐藏绘制。

## 联机增强版贡献者

- **[star-highs](https://github.com/star-highs)**　维护联机增强版，负责功能设计、游戏内实测、版本验收和发布。
- **[OpenAI Codex](https://github.com/codex)**　AI 编程助手，参与播放稳定性改进、超宽屏适配、启动检查与一键更新的开发和回归测试。

## 版本与第三方致谢

[更新记录](CHANGELOG.md) · [构建说明](BUILD.md) · [与原作的合并对照](docs/MERGE.md) · [验收清单](docs/TEST.md)

感谢 [SharpPluginLoader](https://github.com/Fexty12573/SharpPluginLoader) 和 [Better-IN-Q](https://github.com/goldenplums2003/Better-IN-Q) 项目。保留原作及各依赖的权利和许可。SPL 的 MIT 声明位于 Loader/SharpPluginLoader-LICENSE.txt，WebView2 声明见 HuntMusicMod/LICENSE.txt。[Make Me a Hanzi](https://github.com/skishore/makemeahanzi) 的文鼎字形笔画数据按 HuntMusicMod/ARPHICPL.TXT 分发，详见随包说明。
