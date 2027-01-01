# 更新与回退

**首次安装请下载 [Full 整包](https://github.com/star-highs/HuntMusic-MHW/releases/latest)。** 已使用本分支菜单更新功能的玩家可在「设置」中点「一键更新」。看到「已准备好」后保存并退出游戏，等 HuntMusicUpdater.exe 结束再启动。

**升级到 v1.4.3**　已安装 v1.4.0 及以上版本（含 v1.4.3 候选版）的玩家可在菜单更新。重启后请在设置中确认版本为 1.4.3。即使保留旧版的 `trace`、`light` 或 `perf`，新版也不会启动性能采样。旧版[日志说明](卡顿监测.md)保留用于分析历史反馈。

使用 Full 手动安装时，先退出游戏和管理器，把 Full 覆盖的所有同名文件备份到游戏目录外，记录本次新增文件。将包内文件合并到游戏根目录。管理器用户保留旧配置，整包切换，并核对根目录的两个文件均已部署。

新版 `winmm.dll` 会在 .NET 初始化失败时核对同一完整安装包中的「弦月听风-启动检查.exe」。请保持两者配套。旧 Full 加新版七件 Update 可使用新版播放与歌词功能，仍保留原有启动流程。报告出现版本差异时先核对当前版本和共享前置归属。要获得完整的启动修复，请使用对应 Full。

手动回退时，退出游戏并恢复整套安装前备份，含原来的根目录文件和共享前置。仅对本次新增且无其他依赖的文件，可移出游戏目录。不要删除整个 `nativePC` 或 `HuntMusicData`。手动覆盖不产生下文的一键更新备份。

## 更新边界

- 打开设置只读取本地状态。点「检查版本」或「一键更新」才访问 [GitHub 最新稳定版接口](https://docs.github.com/en/rest/releases/releases#get-the-latest-release)。独立进程只发匿名请求，未提供任意地址或令牌配置项。暂无稳定版时可能返回 404。
- 只接受 star-highs/HuntMusic-MHW 的正式标签 vX.Y.Z。按数字比较，拒绝降级。1.4.2-rc.1 可以升级到 1.4.2 正式版。草稿、候选版、意外地址和缺少 SHA-256 的附件均被拒绝。
- 只接受对应版本的 HuntMusic-MHW-vX.Y.Z-Update.zip。校验 [GitHub 资产元数据](https://docs.github.com/en/rest/releases/assets#get-a-release-asset)中的大小和摘要。下载上限 32 MiB，单件解压上限 16 MiB，合计 40 MiB。解压前比对路径集合，禁止重名、额外文件、链接和目录跳转。四个程序集检查名称，另核对 Player、Updater 产品版本和 version.txt。
- 游戏运行期间只暂存。退出后核对原安装文件及暂存文件，短暂占用时会重试。替换前备份全部 7 件，逐件替换并复核。若文件在等待期间被另一个管理器改动，放弃本次替换。已替换的文件出现错误时按相反顺序还原。重启后打开设置会核对运行版本、版本文件和已记录的安装结果。

| 目录 | 自动更新范围 |
| --- | --- |
| nativePC/HuntMusicMod | HuntMusicPlayer.dll、HuntMusicDesktop.exe、HuntMusicUpdater.exe、README.txt、联机说明.txt、version.txt |
| nativePC/plugins/CSharp | HuntMusicWorld.dll |

其余文件由整包或原模组管理器维护。更新器不会写入登录目录、播放列表、Hotkeys.ini 或其他 Mod。执行助手的本机副本缓存在个人播放器数据目录下的 Updater 子目录。版本校验信任指定仓库和 GitHub 的资产摘要，未另设发布者签名。

## 需要手动恢复时

1. 完全退出游戏和管理器。若 HuntMusicUpdater.exe 仍在等待游戏结束，先等它退出。
2. 打开游戏根目录下的 .HuntMusicUpdates。存在 pending.txt 时，打开它所记录的子目录。没有 pending.txt 而需要退回上版时，按日期找到对应安装目录。保留 backup 和 backup.sha256。
3. 将 backup 下的 nativePC 复制回游戏根目录。按照 backup.sha256 中的文件清单恢复原件。如果备份同级还有 added.sha256，请核对列出的新增文件，再将它们移至游戏目录外。若备份不全，用上一版 Full 恢复。使用管理器时也将源包切回相同版本。
4. 在游戏根目录打开 PowerShell。下面的只读命令适用于有 pending.txt 的情况。它会把已恢复文件与备份时保存的 SHA-256 逐项比对。

```powershell
$folder = Get-Content -LiteralPath .HuntMusicUpdates\pending.txt -Raw
if ($folder -notmatch '^\d{8}-\d{6}-[0-9a-f]{32}$') { throw '备份编号无效' }
$lines = Get-Content -LiteralPath ".HuntMusicUpdates\$folder\backup.sha256" -Encoding UTF8
$trial = Test-Path -LiteralPath ".HuntMusicUpdates\$folder\added.sha256"
$expected = if ($trial) { 8 } else { 7 }
if ($lines.Count -ne $expected) { throw '备份清单不完整' }
foreach ($line in $lines) {
    $hash, $file = $line -split '  ', 2
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $hash) { throw $file }
    Write-Output "通过 $file"
}
```

5. 全部通过后，将 .HuntMusicUpdates 内的 pending.txt 和 result.txt 改名保存。若此次选择恢复其他完整版本，先按该版本的 manifest.json 核验。游戏可以正常打开菜单、播放和重开后，再整理旧备份。

## 维护版本

修改 VERSION 并同步 CHANGELOG.md，运行 [BUILD.md](../BUILD.md) 中的构建与验证。候选版使用 vX.Y.Z-rc.N 标签并标记为预发布。每次新构建使用新版本号。将 Full、Update、manifest.json、SHA256SUMS.txt 放到同一个 Release。稳定版发布前需检查 Update 的 digest、文件名和仓库路径。正式发布前核对安装包、启动检查报告和匿名更新结果。
