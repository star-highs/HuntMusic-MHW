using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

internal sealed class BootReport
{
    internal const string RuntimeUrl = "https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0";
    internal const string Issues = "https://github.com/star-highs/HuntMusic-MHW/issues/new";
    internal string Title, Body;
    internal bool Warning;
    internal static BootReport Run(string gameRoot, bool events)
    {
        var install = new BootInstall(gameRoot);
        install.Check();
        string dependencies = BootPrerequisites.Read(gameRoot, install.Spl, install.Player);
        var spl = BootLog.Read(gameRoot);
        var trace = spl.IsHostIssue || !install.HasTrace ? null :
            BootLog.Trace(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        string faults = events ? BootEvents.Read(gameRoot, DateTime.Now.AddHours(-24), 0) : null;
        return Assemble(install, spl, dependencies, trace, faults);
    }

    internal static BootReport Assemble(BootInstall install, BootLog log, string dependencies, string trace, string faults)
    {
        var report = new BootReport();
        var lines = new StringBuilder();
        var tips = new List<string>();
        var dotnet = install.Spl.Where(s=>s.Contains(".NET") || s.Contains("hostfxr")).ToArray();
        if (log.IsHostIssue)
        {
            report.Title = log.MissingHost ? "SPL 未找到 .NET 宿主  ·  0x80008083" : "SPL 的 .NET 宿主初始化未完成";
            if (log.MissingHost)
                tips.Add("日志在查找 hostfxr.dll 时中止，尚未加载 SPL 的 C# 插件。");
            if (log.Code == "0x80008096")
                tips.Add("未解析到所需框架。请核对 SPL 配置是否被旧版覆盖，确认 x64 桌面与基础运行时版本匹配。");
            if (dotnet.Length == 0)
                tips.Add("已找到 x64 运行时。若刚修复过，请完全退出并重开 Steam，启动游戏后核对日志修改时间。若仍报错，核对 DOTNET_ROOT_X64 和 DOTNET_ROOT 的实际指向。");
            else
                tips.Add("核对下方 .NET 位置。若缺失，请安装微软 .NET 10 桌面运行时 x64，或修复现有的配套运行时，再完全重启 Steam。");
            tips.Add("新日志出现 SharpPluginLoader.Core loaded 就已通过这一步。");
        }
        else if (install.Lua.Count > 0)
            report.Title = "发现 LuaEngine 相关 DLL  ·  请排查前置冲突";
        else if (dotnet.Length > 0 && install.ExactWinmm)
            report.Title = "请核对 .NET 8–11 桌面运行时 x64";
        else if (install.Files.Count > 0)
            report.Title = "请核对整包文件和加载顺序";
        else if (log.Error != null)
            report.Title = "SPL 有错误记录，请核对本次启动时间";
        else if (install.Spl.Count + install.Player.Count > 0)
            report.Title = log.HasCore ? "SPL 已加载 Core  ·  另有前置项待核对" : "有前置项目需要核对";
        else
        {
            report.Title = log.HasCore ? "SPL 已加载 Core  ·  核对日志时间" : "已完成文件和运行环境检查";
            tips.Add("若仍闪退，请勾选故障事件后重新检查，并核对 SPL 日志的修改时间是否匹配此次启动。");
        }
        report.Warning = log.IsHostIssue || log.Error != null || install.Files.Count+install.Spl.Count+install.Player.Count+install.Lua.Count > 0;
        lines.AppendLine("弦月听风 · 启动检查 v" + ReleaseInfo.Current + "    " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
        lines.AppendLine(report.Title);
        foreach (string advice in install.Lua) lines.AppendLine("· " + advice);
        lines.AppendLine("仍无法启动，请将本报告、故障时间和复现步骤反馈给仓库作者 star-highs。");
        lines.AppendLine("反馈入口  " + Issues + "（若无访问权限，请通过原测试渠道联系）");
        lines.AppendLine(log.ToString());
        foreach (string s in tips) lines.AppendLine("· " + s);
        Action<string,IEnumerable<string>> section = (name,items) => {
            var group = items.ToArray();
            if (group.Length == 0) return;
            lines.AppendLine().AppendLine(name);
            foreach (string s in group) lines.AppendLine("· " + s);
        };
        section("运行环境建议", install.Spl);
        section("安装检查", install.Files);
        section("播放器检查（与 SPL 分开核对）", install.Player);
        lines.AppendLine().AppendLine("运行环境").AppendLine(dependencies.TrimEnd());
        lines.AppendLine().AppendLine(install.Text.ToString().TrimEnd());
        if (trace != null) lines.AppendLine().AppendLine(trace);
        if (faults != null) lines.AppendLine().AppendLine("Windows 近 24 小时的 MHW 故障事件").AppendLine(faults);
        lines.AppendLine().Append("日志修改时间和 Windows 事件均为本地时间。不同时间或 PID 的记录可能来自不同轮次。");
        report.Body = lines.ToString();
        return report;
    }
}
