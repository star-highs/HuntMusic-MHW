using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Resource is built from the verified individual hashes, never from the selected game.
internal sealed class BootInstall
{
    internal const string Game = "MonsterHunterWorld.exe";
    internal const string Plugins = @"nativePC\plugins\";
    internal const string CSharp = Plugins + @"CSharp\";
    internal const string Loader = CSharp + @"Loader\";
    internal const string Main = Plugins + "HuntMusicMain.dll";
    internal const string Winmm = "winmm.dll";
    internal const string TraceMarker = @"nativePC\HuntMusicMod\quest-diagnostics.txt";
    internal const string VersionFile = @"nativePC\HuntMusicMod\version.txt";
    internal const string RuntimeConfig = Loader + "SharpPluginLoader.runtimeconfig.json";
    internal readonly List<string> Lua = new List<string>();
    internal readonly string Root;
    internal readonly List<string> Files = new List<string>();
    internal readonly List<string> Player = new List<string>();
    internal readonly List<string> Spl = new List<string>();
    internal readonly StringBuilder Text = new StringBuilder();
    internal bool ExactWinmm, ExactMain, HasTrace;
    internal bool ExactConfig, ExactCore, ExactBootstrap, ExactVersion, ExactPlayer;
    internal bool RescueCompatible => ExactWinmm && ExactMain && ExactConfig && ExactCore &&
        ExactBootstrap && ExactVersion && ExactPlayer;
    internal int Matched;
    internal BootInstall(string root) { Root = root; }
    internal string PathOf(string name) { return Path.Combine(Root, name); }
    internal bool Has(string name) { return File.Exists(PathOf(name)); }
    internal static string NearGame(string directory)
    {
        // Also support a manager deploying the tool into nativePC or HuntMusicMod.
        for (int i=0; i<3 && !String.IsNullOrEmpty(directory); i++)
        {
            string root = LocalRoot(directory);
            if (root != null) return root;
            var parent = Directory.GetParent(directory);
            directory = parent == null ? null : parent.FullName;
        }
        return null;
    }

    internal static string LocalRoot(string selection)
    {
        if (String.IsNullOrWhiteSpace(selection)) return null;
        try
        {
            string target = Path.GetFullPath(selection.Trim('"'));
            if (target.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(target)).DriveType == DriveType.Network)
                return null;
            if (String.Equals(Path.GetFileName(target), Game, StringComparison.OrdinalIgnoreCase))
                target = Path.GetDirectoryName(target);
            return File.Exists(Path.Combine(target, Game)) ? target : null;
        }
        catch { return null; }
    }

    internal static string Digest(string path)
    {
        using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var sha = SHA256.Create())
        {
            if (input.Length > 64L * 1024 * 1024) throw new IOException();
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
        }
    }

    internal void Check()
    {
        var differences = new List<string>();
        var bad = new List<string>();
        var totals = new int[3];
        var matched = new int[3];
        BootLuaEngine.Scan(Root, Lua, Text);
        string installed = null;
        try
        {
            var path = PathOf(VersionFile);
            if (new FileInfo(path).Length <= 48)
            {
                string candidate = File.ReadAllText(path).Trim();
                if (Regex.IsMatch(candidate, @"\A[0-9]+\.[0-9]+\.[0-9]+(?:-rc\.[0-9]+)?\z")) installed = candidate;
            }
        }
        catch (IOException) {}
        catch (UnauthorizedAccessException) {}
        bool otherVersion = installed != null && installed != ReleaseInfo.Current;
        Text.AppendLine("已安装版本  " + (installed ?? "未能确认"));
        if (otherVersion)
            Files.Add("已装 v" + installed + "，检测程序对应 v" + ReleaseInfo.Current + "。下列版本差异可能由更新产生。请从对应 Full 复核，保留原有共享前置备份。启动检查程序和 winmm.dll 需来自同一整包。");
        using (var input = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("files.tsv"), Encoding.UTF8))
        {
            string line;
            while ((line = input.ReadLine()) != null)
            {
                var col = line.Split('\t');
                var name = col[0];
                int group = (name == Winmm || name.StartsWith(Loader)) ? 1 : name.StartsWith(CSharp) ? 2 : 0;
                bool optional = name != VersionFile && name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);
                totals[group]++;
                var path = PathOf(name);
                string hash = null;
                string problem = "未找到";
                try { hash = Digest(path); }
                catch (FileNotFoundException) {}
                catch (DirectoryNotFoundException) {}
                catch (UnauthorizedAccessException) { problem = "读取被拒绝"; }
                catch { problem = "读取失败"; }
                if (name == TraceMarker) HasTrace = hash != null;
                bool matches = hash == col[1];
#if CHECKER_PINNED
                if (name == Winmm)
                    matches = hash != null && col.Length == 4 && LoaderIdentity.Matches(path, col[1], col[3]);
#endif
                if (matches)
                {
                    if (name == RuntimeConfig)
                    {
                        ExactConfig = true;
                        Text.AppendLine("SPL 配置  net8.0 · rollForward=Major（项目验证 8–11，配置未限定最高主版本）");
                    }
                    if (name == Loader+"SharpPluginLoader.Core.dll") ExactCore = true;
                    if (name == Loader+"SharpPluginLoader.Bootstrapper.dll") ExactBootstrap = true;
                    if (name == VersionFile) ExactVersion = installed == ReleaseInfo.Current;
                    if (name == @"nativePC\HuntMusicMod\HuntMusicPlayer.dll") ExactPlayer = true;
                    Matched++;
                    matched[group]++;
                    if (name == Winmm) ExactWinmm = true;
                    if (name == Main) ExactMain = true;
                    continue;
                }
                if (!optional && (hash == null || !otherVersion || col[2] == "fixed")) bad.Add(name);
                if (name == RuntimeConfig)
                {
                    bool old = hash == "39a02239b0a74d72dee75c2968e668605f316ad18a4d646143dd67dde8ac908c";
                    Files.Add((old ? "当前是旧版仅 .NET 8 的配置。" : "SPL 运行时配置缺失或与整包不同。") +
                        "请备份共享前置，确认模组覆盖顺序，核对 Loader 下的 SharpPluginLoader.runtimeconfig.json 是否来自新版 Full 整包。");
                }
                if (hash != null)
                {
                    problem = "与整包不同";
                    if (!optional)
                    {
                        if (hash == "de764f893832e0e7b35e239ee20f3bcf14e1f8c9fd3e516a653a9d6ff20bb3c8")
                            problem = "匹配原版 SPL 2.0.0 Core，未使用随包 AR3 兼容核心";
                        problem += " · SHA256 前 12 位 " + hash.Substring(0,12);
                    }
                }
                differences.Add((optional ? "  说明或诊断项 " : "  ") + name + "  " + problem);
            }
        }
        Text.AppendLine("整包文件 · 校验一致 " + Matched + "/" + totals.Sum() + "  |  播放器 " +
            matched[0] + "/" + totals[0] + "  SPL " + matched[1] + "/" + totals[1] +
            "  游戏内显示 " + matched[2] + "/" + totals[2]);
        foreach (string diff in differences) Text.AppendLine(diff);
        if (Has(@"nativePC\nativePC\plugins\HuntMusicMain.dll") || Has(@"nativePC\winmm.dll"))
            Files.Add("发现多套了一层 nativePC。winmm.dll 和 nativePC 应与游戏主程序同级。");
        if (bad.Count > 0)
        {
            if (Matched == 0) Files.Add("所选目录未发现匹配的运行文件。请检查游戏目录、解压层级和管理器部署位置。");
            else if (!Has(Winmm)) Files.Add("游戏主程序旁缺少 winmm.dll。部分管理器只部署 nativePC，请核对整包的根目录文件。");
            else Files.Add("有 " + bad.Count + " 个运行文件与整包不符。核对下方文件列表、覆盖顺序、文件是否被隔离及原有共享前置。");
        }
        if (Has(Winmm) && !ExactWinmm)
            Files.Add("游戏目录的 winmm.dll 不匹配本包。查清它由哪个模组提供，保留原件，暂勿改名或替换。");
        if (!Has("loader.dll") || !Has("dinput8.dll"))
            Player.Add("未找到 Stracker’s Loader 的常见文件组合。若未用其他原生加载器，请核对 Stracker 安装，缺少时菜单可能无响应。");
        if (Has(@".HuntMusicUpdates\pending.txt"))
            Files.Add("上次更新尚有待恢复记录。请完全退出游戏，按 README 的回退步骤检查 .HuntMusicUpdates 中的备份。");
        if (Has("HuntMusicStart.exe"))
            Files.Add("检测到旧版启动前检查器 HuntMusicStart.exe，可能仍只识别 .NET 8。请通过 Steam 直接启动游戏。");
        string[] extras = { "dinput8.dll", "loader.dll", "dxgi.dll", "d3d11.dll", "d3d12.dll", "version.dll",
            "MSVCRT.dll", "ucrtbase.dll", Plugins+"AutoReady.dll", Plugins+"BetterINQ.dll" };
        var present = extras.Where(Has).Select(n=>Path.GetFileName(n)).ToArray();
        Text.AppendLine("其他相关文件  " + (present.Length > 0 ? String.Join("、",present) : "未见常见文件") + "（文件存在不等于已加载）");
        try
        {
            var config = PathOf("graphics_option.ini");
            if (File.Exists(config) && new FileInfo(config).Length < 65536)
            {
                var m = Regex.Match(File.ReadAllText(config), @"(?im)^\s*DirectX12Enable\s*=\s*(On|Off)\s*$");
                if (m.Success) Text.AppendLine("游戏配置  DirectX12Enable=" + m.Groups[1].Value);
            }
        }
        catch {}
        try
        {
            var config = PathOf("loader-config.json");
            if (File.Exists(config) && new FileInfo(config).Length < 65536)
            {
                var m = Regex.Match(File.ReadAllText(config), "(?i)\"enablePluginLoader\"\\s*:\\s*(true|false)");
                if (m.Success)
                {
                    Text.AppendLine("加载器配置  enablePluginLoader=" + m.Groups[1].Value);
                    if (m.Groups[1].Value.Equals("false", StringComparison.OrdinalIgnoreCase))
                        Player.Add("loader-config.json 的 enablePluginLoader 为 false。核对原生插件是否由其他加载器接管。");
                }
            }
        }
        catch {}
    }
}
