using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// Only inspect metadata. In particular, never LoadLibrary a file from the game
// directory or start a dotnet.exe found via PATH.
internal static class BootPrerequisites
{
    const string EdgeKey = @"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
    const string NetKey = @"SOFTWARE\dotnet\Setup\InstalledVersions\x64";
    static readonly string[] Vc = { "msvcp140.dll", "msvcp140_atomic_wait.dll", "vcruntime140.dll", "vcruntime140_1.dll" };
    static readonly string[] Graphics = { "d3d12.dll", "D3DCompiler_47.dll", "d3d11.dll", "dxgi.dll" };

    internal static string Read(string gameRoot, List<string> splProblems, List<string> playerProblems)
    {
        var text = new StringBuilder();
        ReadDotnet(text, splProblems);
        string system = Environment.SystemDirectory;
        ReadNative(gameRoot, system, text, splProblems, Architecture);
        string release = Value(RegistryHive.LocalMachine, RegistryView.Registry64,
            @"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release");
        int number;
        text.AppendLine(".NET Framework 4.x  Release=" + (int.TryParse(release, out number) && number > 0 ? number.ToString() : "未知"));
        ReadWebView(text, playerProblems);
        return text.ToString().TrimEnd();
    }

    // Null means a key was absent. Empty means we could not verify it.
    static string Value(RegistryHive hive, RegistryView view, string path, string name)
    {
        try
        {
            using (var root = RegistryKey.OpenBaseKey(hive, view))
            using (var key = root.OpenSubKey(path, false))
            {
                object value = key == null ? null : key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                return value == null ? null : value.ToString().Trim();
            }
        }
        catch (Exception) { return ""; }
    }

    internal static string Architecture(BinaryReader reader)
    {
        var stream = reader.BaseStream;
        if (stream.Length < 64 || reader.ReadUInt16() != 0x5A4D) return "无效 PE";
        stream.Position = 60;
        int offset = reader.ReadInt32();
        if (offset < 64 || offset > stream.Length - 26) return "无效 PE";
        stream.Position = offset;
        if (reader.ReadUInt32() != 0x4550) return "无效 PE";
        ushort machine = reader.ReadUInt16();
        stream.Position = offset + 24L;
        ushort magic = reader.ReadUInt16();
        if (machine == 0x8664) return magic == 0x20B ? "x64" : "无效 PE";
        if (machine == 0x14C) return "x86";
        if (machine == 0xAA64) return "ARM64";
        return "未知架构";
    }

    static string Architecture(string path)
    {
        try
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new BinaryReader(file))
                return Architecture(reader);
        }
        catch (FileNotFoundException) { return "缺失"; }
        catch (DirectoryNotFoundException) { return "缺失"; }
        catch (Exception) { return "不可读"; }
    }

    internal static void ReadNative(string game, string system, StringBuilder text, List<string> problems, Func<string, string> inspect)
    {
        foreach (string[] group in new[] { Vc, Graphics })
        {
            var systemFiles = new List<string>();
            var localFiles = new List<string>();
            var badSystem = new List<string>();
            var badLocal = new List<string>();
            foreach (string name in group)
            {
                string os = inspect(Path.Combine(system, name));
                string local = inspect(Path.Combine(game, name));
                systemFiles.Add(name + " " + os);
                if (local != "缺失") localFiles.Add(name + " " + local);
                if (os != "x64" && os != "不可读" && os != "未知架构") badSystem.Add(name);
                if (local == "x86" || local == "ARM64" || local == "无效 PE") badLocal.Add(name);
            }
            string title = group == Vc ? "VC++ v14" : "图形组件";
            text.AppendLine(title + "（系统）  " + string.Join("，", systemFiles));
            if (localFiles.Count > 0) text.AppendLine(title + "（游戏目录同名文件）  " + string.Join("，", localFiles));
            if (badSystem.Count > 0)
                problems.Add("系统目录的 " + string.Join("、", badSystem) + " 缺失或架构异常。" +
                    (group == Vc ? "安装或修复微软 VC++ v14 x64 运行库。" : "请检查 Windows 更新并修复系统组件，勿单独下载 DLL。"));
            if (badLocal.Count > 0)
                problems.Add("游戏根目录的 " + string.Join("、", badLocal) + " 可能干扰 x64 加载。先备份，再停用提供这些文件的模组复测。");
        }
    }

    static bool LocalPath(string path)
    {
        // Ignore relative paths, network shares and mapped network drives.
        if (string.IsNullOrWhiteSpace(path) || path.Length < 3 || path[1] != ':' || (path[2] != '\\' && path[2] != '/'))
            return false;
        DriveType type = new DriveInfo(path.Substring(0, 3)).DriveType;
        return type == DriveType.Fixed || type == DriveType.Removable || type == DriveType.Ram;
    }

    static string[] Versions(string folder)
    {
        try { return Directory.GetDirectories(folder); }
        catch (DirectoryNotFoundException) { return new string[0]; }
    }

    static readonly Regex ReleaseName = new Regex(@"^([0-9]+\.[0-9]+\.[0-9]+)(?:-([0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?\z");

    // fxr_resolver also considers preview host versions. A release wins at
    // the same major.minor.patch. Never print a directory's free-form suffix.
    static int ComparePreview(string left, string right)
    {
        if (left == right) return 0;
        if (left.Length == 0) return 1;
        if (right.Length == 0) return -1;
        string[] a = left.Split('.'), b = right.Split('.');
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            int x, y;
            bool nx = int.TryParse(a[i], out x), ny = int.TryParse(b[i], out y);
            if (nx != ny) return nx ? -1 : 1;
            int order = nx ? x.CompareTo(y) : string.CompareOrdinal(a[i], b[i]);
            if (order != 0) return order;
        }
        return a.Length.CompareTo(b.Length);
    }

    sealed class RuntimeFolder
    {
        internal string Folder, Preview;
        internal Version Version;
        internal string Label { get { return Version + (Preview.Length == 0 ? "" : " 预览版"); } }
    }

    // hostfxr picks the newest host. The SPL Major policy instead starts at
    // 8.0 and uses the nearest installed stable desktop train and latest patch.
    // Desktop itself requires the same .NETCore.App train with LatestPatch.
    static RuntimeFolder SelectFolder(string[] folders, bool host, int matchingMajor = 0)
    {
        RuntimeFolder best = null;
        foreach (string folder in folders)
        {
            var match = ReleaseName.Match(Path.GetFileName(folder));
            Version v;
            if (!match.Success || !Version.TryParse(match.Groups[1].Value, out v)) continue;
            string suffix = match.Groups[2].Value;
            if (!host && (suffix.Length != 0 || v.Major < 8 || v.Major > 11 || v.Minor != 0)) continue;
            if (best != null)
            {
                if (!host && v.Major != best.Version.Major)
                {
                    if (best.Version.Major == matchingMajor ||
                        (v.Major != matchingMajor && v.Major > best.Version.Major)) continue;
                }
                else if (v < best.Version || (v == best.Version && ComparePreview(suffix, best.Preview) <= 0)) continue;
            }
            best = new RuntimeFolder { Folder = folder, Version = v, Preview = suffix };
        }
        return best;
    }

    // A shared framework with only a leftover DLL after uninstallation is
    // not a usable installation. Never execute its files or report user paths.
    static bool HasMetadata(string file)
    {
        try
        {
            using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(input, Encoding.UTF8))
            {
                if (input.Length < 16 || input.Length > 16 * 1024 * 1024) return false;
                var prefix = new char[1024];
                string text = new string(prefix, 0, reader.ReadBlock(prefix, 0, prefix.Length)).TrimStart();
                return text.StartsWith("{", StringComparison.Ordinal) &&
                    text.Contains(file.EndsWith(".deps.json") ? "\"runtimeTarget\"" : "\"runtimeOptions\"");
            }
        }
        catch (Exception) { return false; }
    }

    // Check one root at a time. An SDK, PATH, or a second dotnet root cannot
    // supply missing files in the selected installation.
    internal static bool ProbeDotnet(string source, string root, StringBuilder text,
        Func<string, string[]> folders, Func<string, string> inspect, List<string> problems = null,
        Func<string, bool> metadata = null)
    {
        const string Core = "Microsoft.NETCore.App", Desktop = "Microsoft.WindowsDesktop.App";
        var host = SelectFolder(folders(Path.Combine(root, "host", "fxr")), true);
        var desktop = SelectFolder(folders(Path.Combine(root, "shared", Desktop)), false);
        var core = SelectFolder(folders(Path.Combine(root, "shared", Core)), false, desktop == null ? 0 : desktop.Version.Major);
        var summary = new List<string>();
        string arch = host == null ? "未检出" : inspect(Path.Combine(host.Folder, "hostfxr.dll"));
        summary.Add("hostfxr " + (host == null ? "" : host.Label + " ") + arch);
        if (host != null && arch != "x64" && problems != null)
            problems.Add(source + " 下 host\\fxr 的最高版本为 " + host.Label +
                "，其中 hostfxr.dll " + arch + "。旧版不会自动接替。请核对该位置并修复对应版本的 .NET x64 安装。");
        bool ready = arch == "x64" && host.Version.Major >= 8 && host.Preview.Length == 0;
        foreach (var name in new[] { Core, Desktop })
        {
            var runtime = name == Core ? core : desktop;
            if (runtime == null)
            {
                summary.Add(name + " 未检出 8–11 正式版");
                ready = false;
                continue;
            }
            var faults = new List<string>();
            foreach (string file in name == Core
                ? new[] { "coreclr.dll", "hostpolicy.dll", "System.Private.CoreLib.dll" }
                : new[] { "System.Windows.Forms.dll" })
            {
                string status = inspect(Path.Combine(runtime.Folder, file));
                if (status != "x64") faults.Add(file + " " + status);
            }
            if (metadata != null)
                foreach (string file in new[] { name + ".deps.json", name + ".runtimeconfig.json" })
                    if (!metadata(Path.Combine(runtime.Folder, file))) faults.Add(file + " 缺失或异常");
            ready &= faults.Count == 0;
            summary.Add(name + " " + runtime.Label + " " + (faults.Count == 0 ? "x64" : string.Join("、", faults)));
        }
        if (core != null && desktop != null &&
            (core.Version.Major != desktop.Version.Major || core.Version < desktop.Version))
        {
            ready = false;
            summary.Add(core.Version.Major != desktop.Version.Major ? "核心与桌面运行时主版本不同" : "核心运行时补丁版本低于桌面运行时");
        }
        text.AppendLine(".NET x64（" + source + "）  " + string.Join("，", summary));
        return ready;
    }

    static void ReadDotnet(StringBuilder text, List<string> problems)
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool complete = false, earlierIncomplete = false;
        Action<string, string> probe = (source, path) =>
        {
            if (path == null) return;
            try
            {
                if (!LocalPath(path))
                {
                    text.AppendLine(".NET（" + source + "）  位置无法核实");
                    if (!complete && source.StartsWith("DOTNET_ROOT")) earlierIncomplete = true;
                    return;
                }
                string root = Path.GetFullPath(path).TrimEnd('\\');
                if (root.Length == 2) root += "\\";
                if (!roots.Add(root)) return;
                if (ProbeDotnet(source, root, text, Versions, Architecture, complete ? null : problems, HasMetadata)) complete = true;
                else if (!complete) earlierIncomplete = true;
            }
            catch (Exception)
            {
                text.AppendLine(".NET（" + source + "）  无法读取");
                if (!complete) earlierIncomplete = true;
            }
        };
        foreach (string name in new[] { "DOTNET_ROOT_X64", "DOTNET_ROOT" })
            probe(name, Environment.GetEnvironmentVariable(name));
        probe("注册表 x64", Value(RegistryHive.LocalMachine, RegistryView.Registry32, NetKey, "InstallLocation"));
        probe("注册表 x64 另一视图", Value(RegistryHive.LocalMachine, RegistryView.Registry64, NetKey, "InstallLocation"));
        probe("默认目录", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet"));
        if (!complete)
            problems.Add("未在同一位置确认可用的 .NET 8–11 桌面运行时 x64。请安装或修复其中一个正式版，确保核心与桌面运行时主版本相同。");
        else if (earlierIncomplete)
            problems.Add("另一位置有可用的 .NET 桌面运行时，前一位置未确认完整。若 SPL 报 hostfxr 错误，请核对 DOTNET_ROOT_X64、DOTNET_ROOT 与注册表指向。");
    }

    internal static string ValidPv(string raw)
    {
        Version version;
        return Version.TryParse(raw, out version) && version.Major > 0 && version.Revision >= 0 ? version.ToString() : null;
    }

    static void ReadWebView(StringBuilder text, List<string> problems)
    {
        var hits = new List<string>();
        bool unknown = false;
        foreach (RegistryHive hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        foreach (RegistryView view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
        {
            string raw = Value(hive, view, EdgeKey, "pv");
            if (raw == "") unknown = true;
            string version = ValidPv(raw);
            if (version == null) continue;
            string hit = (hive == RegistryHive.LocalMachine ? "系统 " : "当前用户 ") + version;
            if (!hits.Contains(hit)) hits.Add(hit);
        }
        if (hits.Count > 0)
        {
            text.AppendLine("WebView2 Runtime  pv=" + string.Join("，", hits));
            return;
        }
        foreach (var special in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData })
        {
            try
            {
                string root = Environment.GetFolderPath(special);
                if (!LocalPath(root)) continue;
                foreach (string folder in Versions(Path.Combine(root, @"Microsoft\EdgeWebView\Application")))
                {
                    string version = ValidPv(Path.GetFileName(folder));
                    if (version != null && File.Exists(Path.Combine(folder, "msedgewebview2.exe")))
                    {
                        text.AppendLine("WebView2 Runtime  pv 未确认，发现本地文件 " + version);
                        return;
                    }
                }
            }
            catch (Exception) { unknown = true; }
        }
        text.AppendLine("WebView2 Runtime  pv " + (unknown ? "无法核实" : "未检出"));
        problems.Add("若按菜单键（默认 Home）后无法打开面板，请在已安装的应用里核对或修复 Microsoft Edge WebView2 Runtime。");
    }
}
