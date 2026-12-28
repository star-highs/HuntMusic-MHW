# 更新与回退

玩家从测试版 5 升级时直接安装 Full。以后在「设置」里点「一键更新」，看到准备完成后保存并退出游戏。等待 HuntMusicUpdater.exe 结束，再启动游戏查看结果。如果看见回滚提示，当前仍是之前的版本，请先检查磁盘空间、写入权限和模组管理器。

## 更新边界

- 打开设置只读取本地状态。点「检查版本」或「一键更新」才访问 [GitHub 最新稳定版接口](https://docs.github.com/en/rest/releases/releases#get-the-latest-release)。独立进程只发匿名请求，未提供任意地址或令牌配置项。私有仓库和暂无稳定版都可能返回 404。
- 只接受 star-highs/HuntMusic-MHW 的正式标签 vX.Y.Z。按数字比较，拒绝降级。1.4.0 可以更新同版本的 1.4.0-rc.1。草稿、候选版、意外地址和缺少 SHA-256 的附件均被拒绝。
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
3. 将 backup 下的 nativePC 复制回游戏根目录，只覆盖上表中的文件。若其中任一项缺失，用上一版 Full 恢复。使用管理器时也将源包切回相同版本。
4. 在游戏根目录打开 PowerShell。下面的只读命令适用于有 pending.txt 的情况。它会把已恢复文件与备份时保存的 SHA-256 逐项比对。

```powershell
$folder = Get-Content -LiteralPath .HuntMusicUpdates\pending.txt -Raw
if ($folder -notmatch '^\d{8}-\d{6}-[0-9a-f]{32}$') { throw '备份编号无效' }
$lines = Get-Content -LiteralPath ".HuntMusicUpdates\$folder\backup.sha256" -Encoding UTF8
if ($lines.Count -ne 7) { throw '备份清单不完整' }
foreach ($line in $lines) {
    $hash, $file = $line -split '  ', 2
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $hash) { throw $file }
    Write-Output "通过 $file"
}
```

5. 全部通过后，将 .HuntMusicUpdates 内的 pending.txt 和 result.txt 改名保存。若此次选择恢复其他完整版本，先按该版本的 manifest.json 核验。游戏可以正常打开菜单、播放和重开后，再整理旧备份。

## 维护版本

修改 VERSION 并同步 CHANGELOG.md，运行 [BUILD.md](../BUILD.md) 中的构建与验证。候选版使用 vX.Y.Z-rc.N 标签并标记为预发布。每次新构建使用新版本号。将 Full、Update、manifest.json、SHA256SUMS.txt 放到同一个 Release。稳定版发布前需检查 Update 的 digest、文件名和仓库路径。仅在验收通过并获得公开授权后开放仓库及正式发布。
