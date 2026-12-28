using System;
using System.Globalization;

internal static class BootEventsTests
{
    const string Root = @"D:\游戏 测试\Monster Hunter World";
    const string App = "MonsterHunterWorld.exe";
    const string Id = "00000000-1111-2222-3333-444444444444";
    static readonly DateTime T = new DateTime(2025, 11, 3, 11, 2, 45, 123, DateTimeKind.Utc);
    static string Field(string name, string value) => "<Data Name='" + name + "'>" + value + "</Data>";
    static string Event(bool wer, DateTime time, string data)
    {
        string provider = wer ? "Windows Error Reporting" : "Application Error";
        return "<Event xmlns='http://schemas.microsoft.com/win/2004/08/events/event'><System>" +
            "<Provider Name='" + provider + "'/><EventID>" + (wer ? "1001" : "1000") + "</EventID>" +
            "<TimeCreated SystemTime='" + time.ToString("o", CultureInfo.InvariantCulture) + "'/>" +
            "<Computer>secret-machine</Computer></System><EventData>" + data + "</EventData></Event>";
    }

    static string Error(DateTime time, string pid = "0x7024", string id = Id)
    {
        string ft = time.AddMilliseconds(-1845).ToFileTimeUtc().ToString("x", CultureInfo.InvariantCulture);
        return Event(false, time, Field("ExceptionCode", "c0000005") + Field("AppName", App) +
            Field("ProcessCreationTime", "0x" + ft) + Field("ProcessId", pid) +
            Field("ModuleName", @"C:\Fixture\secret-user\d3d11.dll") + Field("FaultingOffset", "000000000015c709") +
            Field("IntegratorReportId", id) + Field("AppPath", Root + @"\" + App) +
            Field("ModulePath", @"C:\Fixture\secret-user\module.dll") + Field("Private", "secret-content"));
    }

    static string Wer(DateTime time) => Event(true, time, Field("EventName", "APPCRASH") +
        Field("P1", App) + Field("P4", "d3d11.dll") + Field("P7", "c0000005") +
        Field("P8", "000000000015c709") + Field("ReportId", Id) + Field("AttachedFiles", "secret-path"));

    static string Get(int pid, params string[] data)
    {
        string s = BootEvents.Summarize(Root, T.AddMinutes(-1), T.AddMinutes(1), pid, data);
        Require(!s.Contains("secret") && !s.Contains(Id) && !s.Contains(Root) && !s.Contains(@":\"), "personal data");
        return s;
    }

    static void Require(bool ok, string label)
    {
        if (!ok) throw new Exception("BootEvents failed: " + label);
    }

    internal static void Run()
    {
        string e = Error(T), w = Wer(T.AddSeconds(5)), none = Get(0);
        string line = Get(0, e);
        Require(none.Contains("未找到") && line.Contains("PID 28708") && line.Contains("启动后 1.845 秒"),
            "hex pid and FILETIME");
        Require(line.Contains(T.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)) &&
            line.Contains("d3d11.dll+0x15C709") && line.Contains("0xC0000005"), "local timestamp and hex formatting");
        Require(Get(28708, w, e) == line && Get(28709, e, w) == none, "pid filter");
        Require(Get(0, w, e, e) == line && Get(0, e, w) == line, "cross-provider deduplication");
        Require(Get(0, w).Contains("1001 报告时间") && Get(28708, w) == none, "WER fallback only without PID");
        Require(Get(0, e.Replace(Root, @"D:\Other"), w) == none, "other installation");
        Require(Get(0, e.Replace(Root, @"\\?\" + Root.ToUpperInvariant())) == line, "extended path");
        Require(Get(0, e.Replace(App, "other.exe").Replace("d3d11.dll", App),
            w.Replace(App, "other.exe").Replace("d3d11.dll", App),
            w.Replace("APPCRASH", "BEX64"), e.Replace("Application Error", "Other")) == none, "unrelated process");
        Require(Get(0, Error(T.AddSeconds(61)), Error(T.AddSeconds(-61))) == none, "time range");
        Require(Get(0, Error(T.AddSeconds(60))) != none && Get(0, Error(T.AddSeconds(-60))) != none, "boundary");
        Require(Get(0, "<bad>", "<!DOCTYPE Event [<!ENTITY x 'secret'>]><Event>&x;</Event>", e,
            e.Replace("<EventData>", "<EventData>" + Field("AppName", App))) == line, "bad XML isolation");
        string bad = Get(0, e.Replace("d3d11.dll", "secret&#10;.dll").Replace("c0000005", "secret")
            .Replace("000000000015c709", "secret").Replace("0x7024", "secret")
            .Replace("0x" + T.AddMilliseconds(-1845).ToFileTimeUtc().ToString("x"), "0xFFFFFFFFFFFFFFFF"));
        Require(bad.Contains("未知模块") && bad.Contains("PID 未知") && bad.Contains("启动时长未知"), "malformed fields");

        string[] old = { App, "0", "0", "kernelbase.dll", "0", "0", "e0434352", "2", "7024",
            T.AddSeconds(-3).ToFileTimeUtc().ToString("x"), Root + @"\" + App };
        string classic = Get(28708, Event(false, T, "<Data>" + string.Join("</Data><Data>", old) + "</Data>"));
        Require(classic.Contains("kernelbase.dll+0x2") && classic.Contains("启动后 3 秒"), "legacy unnamed fields");
        string top = Get(0, Error(T, "23", ""), Error(T.AddSeconds(20), "34", ""),
            Error(T.AddSeconds(-10), "90", ""), Error(T.AddSeconds(30), "47", ""));
        string[] rows = top.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
        Require(rows.Length == 3 && rows[0].Contains("PID 47") && rows[1].Contains("PID 34") &&
            rows[2].Contains("PID 23"), "three most recent, decimal PIDs");
    }
}
