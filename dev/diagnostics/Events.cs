using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Xml;

// The Windows log contains private information. Filter on the server, then
// accept only the fields of the two known crash records. Never format the
// localized event message, exception text, paths or WER report identifiers.
internal static class BootEvents
{
    const string Exe = "MonsterHunterWorld.exe";
    const string None = "指定时段内未找到匹配的 MHW 故障事件。进程提前退出时可能没有记录。";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    internal static string Read(string gameRoot, DateTime sinceLocal, int pid)
    {
        try
        {
            DateTime from = sinceLocal.ToUniversalTime(), to = DateTime.UtcNow;
            if (from > to) return None;
            return Summarize(gameRoot, from, to, pid, Query(from, to, pid));
        }
        catch (UnauthorizedAccessException) { return Denied(); }
        catch (SecurityException) { return Denied(); }
        catch (Exception) { return "读取 Windows 应用程序日志失败，故障事件未核实。"; }
    }

    static string Denied() => "当前账户无权读取 Windows 应用程序日志，故障事件未核实。";

    static IEnumerable<string> Query(DateTime from, DateTime to, int pid)
    {
        string provider = "(EventID=1000 and Provider[@Name='Application Error'])";
        if (pid == 0) provider += " or (EventID=1001 and Provider[@Name='Windows Error Reporting'])";
        string filter = "*[System[(" + provider + ") and TimeCreated[@SystemTime >= '" +
            from.ToString("o", Inv) + "' and @SystemTime <= '" + to.ToString("o", Inv) +
            "']] and EventData[Data='" + Exe + "' or Data='" + Exe.ToLowerInvariant() +
            "' or Data='" + Exe.ToUpperInvariant() + "']]";
        var query = new EventLogQuery("Application", PathType.LogName, filter) { ReverseDirection = true };
        using (var reader = new EventLogReader(query) { BatchSize = 8 })
        {
            for (int i = 0; i < 48; i++)
            {
                using (var record = reader.ReadEvent())
                {
                    if (record == null) yield break;
                    yield return record.ToXml();
                }
            }
        }
    }

    sealed class Crash
    {
        public DateTime Time;
        public Guid Report;
        public int Pid;
        public bool Wer, WrongRoot, UnknownRoot;
        public string Duration, Module, Code, Offset;

        public override string ToString()
        {
            string time = Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff", Inv);
            string info = Wer ? "事件 1001 报告时间（PID、目录和故障时刻未核实）" :
                "事件 1000  PID " + (Pid > 0 ? Pid.ToString(Inv) : "未知") + "  " + Duration +
                (UnknownRoot ? "（目录未核实）" : "");
            return time + "  " + info + "  " + Module + "+" + Offset + "  异常 " + Code;
        }
    }

    internal static string Summarize(string gameRoot, DateTime fromUtc, DateTime toUtc, int pid, IEnumerable<string> records)
    {
        var all = new List<Crash>();
        foreach (string xml in records)
        {
            Crash hit;
            try { hit = Parse(gameRoot, xml); }
            catch (XmlException) { continue; }
            if (hit != null && hit.Time >= fromUtc && hit.Time <= toUtc &&
                (pid == 0 || (!hit.Wer && pid > 0 && pid == hit.Pid))) all.Add(hit);
        }
        // WER normally reports the same crash a few seconds later. Prefer the
        // original event, which has both the process start time and the PID.
        var errors = all.Where(e => !e.Wer).ToList();
        var seen = new HashSet<Guid>();
        var lines = new List<string>();
        foreach (Crash hit in all.OrderByDescending(e => e.Time))
        {
            if (hit.WrongRoot) continue;
            if (hit.Wer && errors.Any(e => e.WrongRoot ||
                (hit.Report != Guid.Empty && hit.Report == e.Report) ||
                ((hit.Report == Guid.Empty || e.Report == Guid.Empty) && e.Module == hit.Module &&
                    e.Code == hit.Code && e.Offset == hit.Offset && Math.Abs((hit.Time - e.Time).TotalSeconds) <= 90))) continue;
            if (hit.Report != Guid.Empty && !seen.Add(hit.Report)) continue;
            lines.Add(hit.ToString());
            if (lines.Count == 3) break;
        }
        return lines.Count == 0 ? None : string.Join(Environment.NewLine, lines);
    }

    static Crash Parse(string gameRoot, string xml)
    {
        if (string.IsNullOrEmpty(xml) || xml.Length > 262144) return null;
        var doc = new XmlDocument { XmlResolver = null };
        using (var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            doc.Load(reader);
        var root = doc.DocumentElement;
        var sys = root?["System"];
        var data = root?["EventData"];
        if (root?.Name != "Event" || sys == null || data == null) return null;
        string provider = sys["Provider"]?.GetAttribute("Name");
        bool wer = sys["EventID"]?.InnerText == "1001" && provider == "Windows Error Reporting";
        if (!wer && (sys["EventID"]?.InnerText != "1000" || provider != "Application Error")) return null;
        DateTime time;
        if (!DateTime.TryParse(sys["TimeCreated"]?.GetAttribute("SystemTime"), Inv,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out time) || time.Year < 2000) return null;
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var legacy = new List<string>();
        foreach (XmlNode node in data.ChildNodes)
        {
            if (!(node is XmlElement item) || item.Name != "Data") continue;
            string key = item.GetAttribute("Name");
            if (key.Length == 0) legacy.Add(item.InnerText);
            else if (fields.ContainsKey(key)) return null;
            else fields.Add(key, item.InnerText);
        }
        string Field(string name, int index = -1)
        {
            string value;
            if (fields.TryGetValue(name, out value)) return value;
            return fields.Count == 0 && index >= 0 && index < legacy.Count ? legacy[index] : "";
        }
        if (wer && Field("EventName") != "APPCRASH") return null;
        if (!Exe.Equals(wer ? Field("P1") : Field("AppName", 0), StringComparison.OrdinalIgnoreCase)) return null;
        var hit = new Crash {
            Time = time, Wer = wer,
            Module = SafeModule(wer ? Field("P4") : Field("ModuleName", 3)),
            Code = Hex(wer ? Field("P7") : Field("ExceptionCode", 6), 8),
            Offset = Hex(wer ? Field("P8") : Field("FaultingOffset", 7), 16)
        };
        Guid.TryParse(wer ? Field("ReportId") : Field("IntegratorReportId", 12), out hit.Report);
        if (wer) return hit;
        string path = Field("AppPath", 10);
        hit.UnknownRoot = string.IsNullOrWhiteSpace(gameRoot) || string.IsNullOrWhiteSpace(path);
        hit.WrongRoot = !hit.UnknownRoot && !SameGame(gameRoot, path);
        hit.Pid = ProcessId(Field("ProcessId", 8), fields.Count == 0);
        hit.Duration = "启动时长未知";
        long ft;
        if (long.TryParse(Unprefix(Field("ProcessCreationTime", 9)), NumberStyles.AllowHexSpecifier, Inv, out ft)
            && ft > 0 && ft <= time.ToFileTimeUtc())
        {
            DateTime start = DateTime.FromFileTimeUtc(ft);
            if (start.Year >= 2000)
                hit.Duration = "启动后 " + (time - start).TotalSeconds.ToString("0.###", Inv) + " 秒";
        }
        return hit;
    }

    static bool SameGame(string folder, string path)
    {
        try
        {
            string Full(string p) => Path.GetFullPath(p.StartsWith(@"\\?\", StringComparison.Ordinal) ? p.Substring(4) : p);
            return Full(Path.Combine(folder, Exe)).Equals(Full(path), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception) { return false; }
    }

    static string SafeModule(string value)
    {
        // Some error records supply a full path instead of a module name.
        string leaf = value.Substring(Math.Max(value.LastIndexOf('/'), value.LastIndexOf('\\')) + 1);
        if (leaf.Length < 5 || leaf.Length > 96 || leaf.Any(c => !char.IsLetterOrDigit(c) && "._-+ ".IndexOf(c) < 0))
            return "未知模块";
        switch (Path.GetExtension(leaf).ToLowerInvariant())
        {
            case ".dll": case ".exe": case ".asi": case ".drv": case ".sys": case ".ocx": return leaf;
            default: return "未知模块";
        }
    }

    static string Unprefix(string s) => s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? s.Substring(2) : s;

    static string Hex(string s, int width)
    {
        ulong number;
        s = Unprefix(s);
        if (s.Length > width || !ulong.TryParse(s, NumberStyles.AllowHexSpecifier, Inv, out number)) return "未知";
        return "0x" + number.ToString(width == 8 ? "X8" : "X", Inv);
    }

    static int ProcessId(string s, bool legacy)
    {
        int n;
        if (!legacy && int.TryParse(s, NumberStyles.None, Inv, out n)) return n;
        return int.TryParse(Unprefix(s), NumberStyles.AllowHexSpecifier, Inv, out n) && n > 0 ? n : 0;
    }
}
