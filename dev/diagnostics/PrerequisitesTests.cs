using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

internal static class BootPrerequisitesTests
{
    static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception("Prerequisites: " + reason);
    }

    static string Image(ushort machine, ushort magic, int offset = 80)
    {
        var bytes = new byte[160];
        bytes[0] = 0x4d;
        bytes[1] = 0x5a;
        BitConverter.GetBytes(offset).CopyTo(bytes, 60);
        BitConverter.GetBytes(0x4550).CopyTo(bytes, 80);
        BitConverter.GetBytes(machine).CopyTo(bytes, 84);
        BitConverter.GetBytes(magic).CopyTo(bytes, 104);
        using (var reader = new BinaryReader(new MemoryStream(bytes)))
            return BootPrerequisites.Architecture(reader);
    }

    static bool Net(string host, string core, string desktop, string wrong = "", string expected = "")
    {
        var text = new StringBuilder();
        var result = BootPrerequisites.ProbeDotnet("test", @"C:\never-print", text,
            path => {
                string versions = path.EndsWith("fxr") ? host : path.EndsWith("NETCore.App") ? core : desktop;
                return Array.ConvertAll(versions.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries),
                    v => Path.Combine(path, v));
            }, path => Path.GetFileName(path) == wrong ? "x86" : "x64", null, path => Path.GetFileName(path) != wrong);
        Check(!text.ToString().Contains("never-print"), "dotnet path leaked");
        Check(text.ToString().Contains("Microsoft.WindowsDesktop.App") && text.ToString().Contains("Microsoft.NETCore.App"),
            "both framework statuses");
        if (expected.Length > 0)
            Check(text.ToString().Contains("Microsoft.WindowsDesktop.App " + expected + " x64"), "desktop version " + expected);
        return result == DesktopState.Ready;
    }

    internal static void Run()
    {
        Check(Image(0x8664, 0x20b) == "x64", "PE32+");
        Check(Image(0x14c, 0x10b) == "x86", "PE32");
        Check(Image(0xaa64, 0x20b) == "ARM64", "ARM64");
        Check(Image(0x8664, 0x10b) == "无效 PE", "inconsistent optional header");
        Check(Image(0x8664, 0x20b, int.MaxValue) == "无效 PE", "offset overflow");
        Check(Image(0x8664, 0x20b, -1) == "无效 PE", "negative offset");
        Check(Net("10.0.3,8.0.22", "8.0.9,10.0.3,8.0.23", "8.0.23"), "numeric order, host roll-forward");
        Check(Net("8.0.0", "8.0.20", "8.0.17"), "later core patch");
        Check(!Net("", "8.0.0", "8.0.0"), "missing host");
        Check(!Net("8.0.0", "8.0.0", ""), "core alone");
        Check(!Net("8.0.0", "", "8.0.0"), "desktop alone");
        Check(!Net("", "", ""), "missing everything");
        foreach (string v in new[] { "8.0.23", "9.0.1", "10.0.3", "11.0.0" })
            Check(Net(v, v, v, expected: v), "only one stable desktop " + v);
        Check(Net("8.0.23", "10.0.3", "10.0.3"), "host 8 can initialize newer matched frameworks");
        Check(Net("10.0.3", "10.0.3,8.0.23", "10.0.3", expected:"10.0.3"), "earlier base runtime alone");
        Check(Net("10.0.3", "8.0.23,10.0.3", "10.0.3", expected:"10.0.3"), "framework enumeration order");
        Check(Net("10.0.3", "8.0.23,10.0.3", "10.0.3,8.0.9,8.0.23", expected:"8.0.23"), "nearest stable desktop, latest patch");
        Check(!Net("10.0.3", "10.0.3", "8.0.23,10.0.3"), "lower desktop must not be skipped");
        Check(!Net("10.0.3", "8.0.23", "10.0.3"), "older core only");
        Check(!Net("11.0.0", "11.0.0", "8.0.23"), "newer core only");
        Check(!Net("7.0.1", "7.0.1", "7.0.1"), "unsupported previous major");
        Check(!Net("12.0.1", "12.0.1", "12.0.1"), "outside verified major range");
        Check(!Net("11.0.0-preview.3", "10.0.3", "10.0.3"), "preview host");
        Check(!Net("11.0.0", "11.0.0-preview.2", "11.0.0"), "preview core");
        Check(!Net("10.0.3", "8.0.23", "8.0.2-preview.3"), "preview only");
        Check(!Net("8.0.1", "8.0.9", "8.0.23"), "older core patch");
        foreach (string wrong in new[] { "hostfxr.dll", "coreclr.dll", "System.Windows.Forms.dll",
            "hostpolicy.dll", "System.Private.CoreLib.dll", "Microsoft.NETCore.App.deps.json",
            "Microsoft.WindowsDesktop.App.deps.json", "Microsoft.WindowsDesktop.App.runtimeconfig.json" })
            Check(!Net("10.0.3", "10.0.3", "10.0.3", wrong), "wrong architecture or missing metadata " + wrong);
        foreach (string[] fxr in new[] {
            new[] { "8.0.23", "10.0.3", "10.0.3-preview.9" },
            new[] { "10.0.3", "11.0.0-preview.10", "11.0.0-preview.2" },
            new[] { "10.0.3-preview.9", "10.0.3", "8.0.23" }
        })
        {
            var warnings = new List<string>();
            var output = new StringBuilder();
            var resolution = BootPrerequisites.ProbeDotnet("DOTNET_ROOT_X64", @"C:\never-print", output,
                folder => folder.EndsWith("fxr") ? fxr : new[] { "8.0.23" },
                file => file == Path.Combine(fxr[1], "hostfxr.dll") ? "缺失" : "x64", warnings);
            Check(resolution == DesktopState.Damaged && warnings.Count == 1 && warnings[0].Contains("最高版本") && warnings[0].Contains("缺失"),
                "broken latest host must not fall back to an older installation");
            Check(!output.ToString().Contains("preview") && !warnings[0].Contains("preview"), "untrusted prerelease text");
        }
        Check(BootPrerequisites.ValidPv("159.0.4402.78") == "159.0.4402.78", "WebView2 pv");
        foreach (string raw in new[] { null, "", "0.0.0.0", "1.2", "159.0.4402.78\ninjection", "private" })
            Check(BootPrerequisites.ValidPv(raw) == null, "invalid WebView2 pv");
        var problems = new List<string>();
        var text = new StringBuilder();
        const string game = @"D:\never-print\game", os = @"C:\never-print\os";
        BootPrerequisites.ReadNative(game, os, text, problems, path =>
            path.StartsWith(game) ? (path.EndsWith("dxgi.dll") ? "x64" : "缺失") : "x64");
        Check(problems.Count == 0, "healthy OS and optional x64 proxy");
        BootPrerequisites.ReadNative(game, os, text, problems, path =>
            path.StartsWith(game) ? (path.EndsWith("dxgi.dll") ? "x86" : "缺失") :
            path.EndsWith("msvcp140_atomic_wait.dll") ? "缺失" : "x64");
        Check(problems.Count == 2 && problems[0].Contains("msvcp140_atomic_wait.dll")
            && problems[1].Contains("dxgi.dll"), "missing v14 dependency and wrong local architecture");
        Check(!text.ToString().Contains("never-print") && !string.Join(" ", problems).Contains("never-print"), "native path leaked");
    }
}
