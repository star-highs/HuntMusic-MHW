# 从 SPL 2.0.0 构建启动失败提示

正常开发用 `vendor/runtime/winmm.dll`，按[主构建说明](../../BUILD.md)生成 Player 与 World。这里只在整包内容变化或复核原生构建时使用。本目录的工具在项目内创建临时副本，不读取真实游戏目录，不改 Steam、系统运行时或其他模组。

## 来源与基线

| 输入 | 版本或核验值 |
| --- | --- |
| [SharpPluginLoader 2.0.0](https://github.com/Fexty12573/SharpPluginLoader/releases/tag/2.0.0) | [e9ebb5989e4b8288d7461ed50907ebefb2ac40d2](https://github.com/Fexty12573/SharpPluginLoader/tree/e9ebb5989e4b8288d7461ed50907ebefb2ac40d2) |
| 官方 Windows ZIP 的 SHA-256 | `d493ef45c956a735ead012bfe1c7a70a2d92f74c9d3fdf9f1bb514ad735eab09` |
| 以上 ZIP 的原始 winmm.dll | `bdc7be03efe2540fc4bddf24b8d7077baa82bd01c596fc086bf37c1f1d68a934` |
| 随包 Default.bin 中的 cimgui.dll | `afdbadeb0503e65f3e0883770eb51a10054957b731a73d84484248ef763b2036` |
| cimgui 与 Dear ImGui 的源码对应关系 | [63cf31a](https://github.com/Fexty12573/cimgui/tree/63cf31a8bbe36d6e03e3415759014ee666b2108b) 所用的 [c00ea01](https://github.com/thedmd/imgui/tree/c00ea01a44ae157b15dafabbeb874e47f3fd7dd7) |
| 参考的 vcpkg 基线 | [13bde2ff13192e1b2fdd37bd9b475c7665ae6ae5](https://github.com/microsoft/vcpkg/tree/13bde2ff13192e1b2fdd37bd9b475c7665ae6ae5) |

[deps.json](deps.json) 固定 13 个下载输入的 URL 与 SHA-256。原生编译使用 nethost 8.0.0 的静态 /MD 版本、zlib 1.3.1、tinyobjloader 2.0.0rc9、WIL 1.0.240122.1、nlohmann/json 3.11.3、DirectXMath feb2024、D3DX12 may2021、DirectXTK 和 DirectXTK12 dec2023 头文件及 2024.1.1.1 的 x64 Release 库。cimgui 导入库由随包版本的 1,395 个具名导出生成。SPL 内置的 SafetyHook、Zydis 等随固定源码使用。

保留 SPL 的 [MIT 许可](../../vendor/runtime/nativePC/plugins/CSharp/Loader/SharpPluginLoader-LICENSE.txt)。[原生依赖声明](THIRD-PARTY.txt)随播放器 README.txt 一起分发。保留现有 AR3 Core、Bootstrapper、Default.bin 和运行时配置。不要把上游整包覆盖到 vendor。

## 操作步骤

使用 x64 的 MSVC v143 开发命令环境，确保 `cl`、`lib`、`link` 和 Git 可用。本次测试用 VS 2022 14.44.35207 工具目录、Windows SDK 10.0.26100.0、Python 3.12 x64 和 pefile 2024.8.26。日常 C# 构建依赖和 Framework 4.7 引用程序集见主构建说明。

1. 在根目录运行 `pwsh -NoProfile -File dev/build.ps1`，核对构建结果。保存一份独立的官方原始 `winmm.dll`，下例以 `local/inputs/SPL-2.0.0/winmm.dll` 为例。
2. 准备四个独立解压的 x64 Desktop Runtime 根目录。每个目录都应有同版本的 `host/fxr`、`shared/Microsoft.NETCore.App` 和 `shared/Microsoft.WindowsDesktop.App`。第一个用 8。测试只改隔离子进程的环境。
3. 在项目根目录运行以下命令。离线构建可预先把 deps.json 的原始内容按键名放到 `dev/bin/native-inputs`，可用 `--inputs` 指定独立缓存。

```powershell
python -m pip install pefile==2024.8.26
$original = "local/inputs/SPL-2.0.0/winmm.dll"
$roots = "local/inputs/net8","local/inputs/net9","local/inputs/net10","local/inputs/net11"
python -X utf8 dev/native/build.py --original $original --test @roots
if ($LASTEXITCODE) { throw 'SPL check failed' }
```

结果在 `dev/bin/native`。不传 `--adopt` 时保留当前 vendor。确认构建结果后，重复上一条 Python 命令并加 `--adopt`。脚本复测后把旧文件和清单备份到 `local/native-backups/<旧 DLL SHA-256>`，只更换 vendor 中的 winmm.dll 和相应清单项。需要恢复时，先核对备份及其他固定文件，再一起还原。之后重新执行主构建、校验、回归、打包和 `--verify`。

## 核验范围

- 每次先在临时目录编译未修改的 26 个上游编译单元，再应用 [源码补丁](spl-startup.patch)，编译 [Startup.cpp](Startup.cpp)，最后通过独立编译单元链接检查器指纹。全程不改发行二进制。编译使用 /MD、/O2、/GL、/LTCG、/Brepro，路径映射消除本机临时目录。完整参数见 [build.py](build.py)。
- [verify_loader.py](verify_loader.py) 核对 2,665 个导出的名称、序号和转发目标，2,664 个转发项、一个本地 get_hostfxr_path、84 个 cimgui 延迟导入及 21 个启动依赖 DLL。逐符号导入差异另行输出。两次干净构建的基线和候选 DLL 在相同输入下分别得到一致的哈希。源码重建与官方 DLL 的文件哈希有差异。
- [probe_host.py](probe_host.py) 在 x64 Python 子进程中分别调用官方、重建基线及修改版 DLL 的实际导出并初始化配套 hostfxr。[test_loader.py](test_loader.py) 另建名为 `HuntMusicBootFixture.exe` 的隔离测试宿主，链接实际 CoreClr 对象与检查器调用代码。仅测试构建识别这个名字，以免干扰更新器的游戏进程判断。测试同时核验发行版只含真实游戏名。记录四种正常宿主的 `SharpPluginLoader.Core loaded` 和 OnUpdate 入口，核对缺少宿主、宿主损坏、仅 Core、缺少 AR3 Core、助手缺失或被替换、重复诊断、其他程序或缺少音乐 Mod 时的分支。替身检查器在父进程返回后才写回收到的参数。四个单版本根目录齐备时，[test_mixed.py](test_mixed.py) 再以隔离副本组合 16 套真实宿主与框架，核对选用的基础框架和检查器结论，并复查 7 组缺件。此步骤没有启动 Steam、游戏渲染或安装器。
- 启动流程复用上游 CRT 入口。正常时在九个托管入口全部就绪后继续创建框架。失败时先停止本次不完整的初始化。仅当本地游戏主程序、音乐入口和 Player 同时存在时尝试诊断。新增的文件检查、UI 和子进程启动均在 DllMain 外。参见[微软 DLL 指南](https://learn.microsoft.com/en-us/windows/win32/dlls/dynamic-link-library-best-practices)和 [CreateProcessW](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessw)。
- 自动启动只使用游戏根目录的匹配检查器，固定路径、阶段和八位错误码。检查器文件及其上级目录保持打开直至子进程创建完成。发现目录重解析点、文件不可读或摘要不匹配时，提示手动复核。详细流程见[启动检查与修复](../diagnostics/说明.md)。

## 两个文件如何相互核对

v1.4.1 正式版、rc.2 和 rc.1 均在 8.0.23、9.0.23、10.0.3 和 11.0.1 四个隔离的 x64 桌面运行时根目录中完成了上述检查。下表列出配套文件的原始 SHA-256。后续改版以对应版本的发行清单为准。

| 游戏根目录文件 | SHA-256 |
| --- | --- |
| v1.4.1 · `winmm.dll` | `92c16dcb26355307e58ced7f68af4fa88ed578d9837983cad51fad24689cf4c1` |
| v1.4.1 · `弦月听风-启动检查.exe` | `3c103e22b683a41a74e8d7cf9cfe947d04536d64015d408b7bd4565dae9c9499` |
| rc.2 · `winmm.dll` | `253a842b01c4b67316db654cff1ab24674274188b2d99f29e76075252609fb2d` |
| rc.2 · `弦月听风-启动检查.exe` | `88957cc3872873734100bec8f63631668fb8f50e9b04e18d4fec398eab13ebee` |
| rc.1 · `winmm.dll` | `4a3a52410fae5eda123c536d646be47ad727dfe22be1571dd870dcf85559b66e` |
| rc.1 · `弦月听风-启动检查.exe` | `fd8b989d73f79ee1fd27648ef383755d8adb265b467c1ec0944bfb3a55eaf785` |

原生入口内嵌检查器整个文件的 SHA-256。检查器验证加载器中的指纹与当前执行文件一致，再按[编译时固定的偏移](identity.py)校验原生文件。为解决相互引用，校验时只在内存副本中清除 64 字节指纹、链接器 32 字节 /Brepro 构建标识和四处重复时间戳。时间戳必须一致并与构建标识的末 4 字节相符。这里不单独核验构建标识前 28 字节。ZIP、vendor 清单及发行 manifest.json 核对整个文件的原始字节。

检查器所嵌资源随整包其余文件变动。即使只改随包说明，也要重新生成配套加载器。检查器指纹不符时打包脚本会停止。单独的 Update 始终只含七件，菜单更新不会替换这两个根目录文件。
