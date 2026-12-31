using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

// No paths, commands, URLs or arbitrary diagnostic strings from the caller.
internal sealed class StartupFailure
{
    internal readonly DateTime When;
    internal readonly string Stage, Code;
    internal readonly string Description;

    StartupFailure(string stage, uint code, string description)
    {
        When = DateTime.Now;
        Stage = stage;
        Code = "0x" + code.ToString("X8", CultureInfo.InvariantCulture);
        Description = description;
    }

    internal static StartupFailure Parse(string[] args)
    {
        uint code;
        if (args.Length != 3 || args[0] != "--startup" || !Regex.IsMatch(args[2], @"\A[0-9A-Fa-f]{8}\z") ||
            !uint.TryParse(args[2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code) || code == 0)
            return null;
        switch (args[1])
        {
            case "path": return new StartupFailure(args[1], code, "查找 hostfxr");
            case "load": return new StartupFailure(args[1], code, "加载 hostfxr");
            case "init": return new StartupFailure(args[1], code, "初始化 .NET 宿主");
            case "delegate": return new StartupFailure(args[1], code, "获取托管入口");
            default: return null;
        }
    }

    internal bool CanOffer(BootInstall install, DesktopState desktop)
    {
        if (desktop != DesktopState.Missing || !install.RescueCompatible) return false;
        return (Stage == "path" && Code == "0x80008083") || (Stage == "init" && Code == "0x80008096");
    }

    internal static string GameRoot()
    {
        string root = BootInstall.LocalRoot(AppDomain.CurrentDomain.BaseDirectory);
        if (root == null || !File.Exists(Path.Combine(root, BootInstall.Main))) return null;
        return root;
    }
}
