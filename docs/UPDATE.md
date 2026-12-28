# 更新与回退

玩家从测试版 5 升级时直接安装 Full。以后在「设置」里点「一键更新」，看到准备完成后保存并退出游戏。等待 HuntMusicUpdater.exe 结束，再启动游戏查看结果。如果看见回滚提示，当前仍是之前的版本，请先检查磁盘空间、写入权限和模组管理器。

## 私有更新测试

仅适用于已收到专用覆盖包、安装了原版 1.4.0-rc.1 Full 且 GitHub CLI 已登录有权访问本仓库的 Windows 电脑。没有测试入口时，私有阶段请使用 Full 安装。

1. 退出游戏，备份游戏目录下 nativePC/HuntMusicMod 的 HuntMusicPlayer.dll 和 HuntMusicUpdater.exe，再把测试入口 ZIP 的 nativePC 覆盖到游戏根目录。管理器用户请确保入口覆盖在 rc.1 之后。若游戏尚不能启动，请直接使用新版 Full 和启动检查工具。
2. 从 Steam 启动游戏，进入据点，打开设置。核对当前版本为 1.4.0-rc.1，状态栏注明「私有测试」。点击「一键更新」，也可先点「检查版本」查看目标。工具只向固定的 GitHub 仓库查询 v1.4.0-rc.2，使用本机已登录的 GitHub CLI，不要求填写令牌。
3. 等待「已准备好」后正常保存退出，等 HuntMusicUpdater.exe 结束再重开。核对菜单显示已安装 1.4.0-rc.2，运行游戏根目录的「弦月听风-启动检查.exe」核对 23/23 和 rollForward=Major。检查热键、账号和歌单。更新成功会恢复普通稳定版入口。若管理器会重新部署，验收成功后换成 rc.2 Full 并停用测试覆盖包。

专用入口从私有预发布下载完整包，校验发布标记、附件名、大小、GitHub 摘要和构建时固定的完整包 SHA-256。除下表七件之外，只将已知的 rc.1 原版 runtimeconfig.json 换为兼容版，并新增启动检查程序。配置已被其他模组改过，或游戏根目录已有同名检测器时会中止，保留原文件。不会替换 SPL Core、winmm.dll 或其他共享前置。测试入口限定本机 CLI 版本，更新 CLI 后需要重新生成入口。

若测试失败，先退出游戏。通常会自动回滚。需手工恢复时按下文从 backup 恢复八件，新增检测器按 added.sha256 核对后移出游戏目录。回到标准 rc.1 时再恢复第一步备份的两个原文件。检测器或运行时文件存在冲突时，先保留现有副本并确认来源。

## 更新边界

- 常规版本打开设置只读取本地状态。点「检查版本」或「一键更新」才访问 [GitHub 最新稳定版接口](https://docs.github.com/en/rest/releases/releases#get-the-latest-release)。独立进程只发匿名请求，未提供任意地址或令牌配置项。私有仓库和暂无稳定版都可能返回 404。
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
3. 将 backup 下的 nativePC 复制回游戏根目录。常规更新恢复上表中的七件。rc.1 私有入口测试还需恢复第八件 SharpPluginLoader.runtimeconfig.json，并按 added.sha256 核对新增的启动检查程序后将它移出游戏目录。若备份不全，用上一版 Full 恢复。使用管理器时也将源包切回相同版本。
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

修改 VERSION 并同步 CHANGELOG.md，运行 [BUILD.md](../BUILD.md) 中的构建与验证。候选版使用 vX.Y.Z-rc.N 标签并标记为预发布。每次新构建使用新版本号。将 Full、Update、manifest.json、SHA256SUMS.txt 放到同一个 Release。稳定版发布前需检查 Update 的 digest、文件名和仓库路径。仅在验收通过并获得公开授权后开放仓库及正式发布。
