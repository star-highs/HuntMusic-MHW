using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Never include an arbitrary line in a sharable report. SPL prints user names,
// security identifiers, file paths and texture handles while rendering.
internal sealed class BootLog
{
    internal const string Name = BootInstall.Loader + "SharpPluginLoader.log";
    internal const string HostPath = "Failed to get hostfxr path";
    internal const string HostInit = "Failed to initialize hostfxr";
    const string Core = "[Bootstrapper] SharpPluginLoader.Core loaded";
    const string World = "Loading plugin HuntMusicWorld";
    const string Level = "Loading plugin HuntMusicLevel";
    static readonly string[] Stages = {
        "[Preloader] Initializing CLR / NativePluginFramework", "Loading bootstrapper from", Core,
        "[Preloader] Initialized", Level, World,
        "Initializing D3D module for D3D11", "Initializing D3D module for D3D12",
        "Initialized D3D11", "Initialized D3D12"
    };
    static readonly string[] Errors = {
        HostPath, "Failed to load hostfxr", "Failed to get hostfxr functions", HostInit,
        "Failed to load bootstrapper assembly", "Failed to get bootstrapper initialize function",
        "[Preloader] Failed to find WinMain call address",
        "[AddressRepo] Failed to find game revision function", "[AddressRepo] Failed to find address for",
        "Failed to get D3D11 device during initialization", "Failed to get D3D12 device during initialization",
        "Failed to get DXGI swap chain description", "Failed to initialize ImGui Win32",
        "Failed to create ImGui D3D12 device objects"
    };
    internal string Error, Code, Revision, Source;
    internal DateTime? Written;
    internal bool Outdated(DateTime reference) => Written.HasValue &&
        (Written.Value < reference.AddMinutes(-2) || Written.Value > reference.AddSeconds(15));
    internal readonly List<string> Seen = new List<string>();
    internal bool HasCore { get { return Seen.Contains(Core); } }
    internal bool MissingHost { get { return Error == HostPath && Code == "0x80008083" && !HasCore; } }
    internal bool IsHostIssue { get { return !HasCore && Error != null && Error.Contains("hostfxr"); } }

    internal static string Head(string path, int max)
    {
        using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = new StreamReader(s, Encoding.UTF8, true))
        {
            var chars = new char[max];
            int n = r.ReadBlock(chars, 0, max);
            return new string(chars, 0, n);
        }
    }
    internal static BootLog Read(string root)
    {
        string path = Path.Combine(root, Name);
        try
        {
            var parsed = Parse(Head(path, 512*1024));
            parsed.Written = File.GetLastWriteTime(path);
            parsed.Source = "SPL 日志修改时间  " + parsed.Written.Value.ToString("yyyy-MM-dd HH:mm:ss");
            return parsed;
        }
        catch (FileNotFoundException) { return Missing(); }
        catch (DirectoryNotFoundException) { return Missing(); }
        catch { return new BootLog { Source = "SPL 日志无法读取。请在游戏完全退出后再查。" }; }
    }
    static BootLog Missing() { return new BootLog { Source = "未找到 SharpPluginLoader.log。可能尚未启动或前置未写入日志。" }; }
    internal static BootLog Parse(string text)
    {
        var result = new BootLog();
        using (var lines = new StringReader(text))
        {
            string line;
            while ((line = lines.ReadLine()) != null)
            {
                int tag = line.IndexOf("| SPL ]", StringComparison.Ordinal);
                if (tag < 0) continue;
                var msg = line.Substring(tag+7).TrimStart();
                var rev = Regex.Match(msg, @"^\[AddressRepo\] Game revision: (\d{1,10})\b");
                if (rev.Success)
                {
                    result = new BootLog { Revision = rev.Groups[1].Value };
                    continue;
                }
                string hit = Array.Find(Stages, key => msg.StartsWith(key, StringComparison.Ordinal));
                if (hit != null && !result.Seen.Contains(hit)) result.Seen.Add(hit);
                string error = Array.Find(Errors, key => msg.StartsWith(key, StringComparison.Ordinal));
                if (error == null) continue;
                if (result.Error != null && !error.Contains("hostfxr")) continue;
                result.Error = error;
                var value = Regex.Match(msg.Substring(error.Length), @"^\s*:\s*(0[xX][a-fA-F0-9]{1,8}|-?[0-9]{1,10})\b");
                result.Code = value.Success ? Normalize(value.Groups[1].Value) : null;
            }
        }
        return result;
    }
    static string Normalize(string code)
    {
        long num;
        bool hex = code.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        if (long.TryParse(hex ? code.Substring(2) : code, hex ? NumberStyles.HexNumber : NumberStyles.Integer,
            CultureInfo.InvariantCulture, out num) && num >= int.MinValue && num <= uint.MaxValue)
            return "0x" + unchecked((uint)num).ToString("X8");
        return null;
    }
    public override string ToString()
    {
        var text = new StringBuilder().AppendLine(Source);
        if (Revision != null) text.AppendLine("游戏版本  " + Revision);
        if (Seen.Count > 0)
        {
            text.AppendLine("启动记录  " + String.Join(" → ", Seen.Select(x=>x.Replace("[Preloader] ","").Replace("[Bootstrapper] ","").Replace("Loading bootstrapper from","Loading bootstrapper"))));
        }
        if (Error != null)
            text.AppendLine("记录到  " + Error + (Code == null ? "" : "  " + Code) + (MissingHost ? "（-2147450749）" : ""));
        return text.ToString().TrimEnd();
    }

    // This file can span many game sessions. Only extract the newest known
    // session, with its own timestamp and PID. It may predate the failed start.
    internal static string Trace(string localAppData)
    {
        try
        {
            var content = Head(Path.Combine(localAppData, @"HuntMusic\MHW\quest-trace.log"), 1024*1024);
            return TraceSummary(content);
        }
        catch { return "未读取到 World 阶段记录。"; }
    }
    internal static string TraceSummary(string content)
    {
        var found = new List<string>();
        string pid = null, stamp = null, flags = "";
        var stages = new Regex(@"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})\.\d{3} pid=([0-9]{1,10}) thread=\d+ epoch=0 (load|startup-local|stage-ready|update|render-resume|screen|hud|lyrics)\b");
        foreach(var line in content.Split('\n'))
        {
            var m = stages.Match(line);
            if (!m.Success) continue;
            string mark = m.Groups[3].Value;
            if (mark == "load")
            {
                stamp = m.Groups[1].Value;
                pid = m.Groups[2].Value;
                found.Clear();
                flags = Regex.Match(line, @" AutoReady=(?:True|False) HuntMusicMain=(?:True|False)\b").Value;
            }
            if (pid == m.Groups[2].Value && !found.Contains(mark)) found.Add(mark);
        }
        return pid == null ? "未找到 World 加载标记。" :
            "最近一次 World 加载  " + stamp + "  PID " + pid + flags + Environment.NewLine + String.Join(" → ",found);
    }
}
