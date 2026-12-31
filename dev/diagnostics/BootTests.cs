using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal static class BootTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }
    const string Header = "[ 05:37:44.3338205 | SPL ] [AddressRepo] Game revision: 421810\r\n" +
        "[ 05:37:45.3027234 | SPL ] [Preloader] Initializing CLR / NativePluginFramework\r\n";
    const string Fail = "[ 05:37:45.3030627 | SPL ] Failed to get hostfxr path: -2147450749\r\n";
    const string Normal = "[ 04:50:29.9991122 | SPL ] Loading bootstrapper from C:\\Fixture\\private\\abc\r\n" +
        "[ 04:50:30.0001122 | SPL ] [Bootstrapper] SharpPluginLoader.Core loaded\r\n" +
        "[ 04:50:30.0011122 | SPL ] [Core] Uploading internal call NotificationError\r\n" +
        "[ 04:50:30.0021122 | SPL ] Plugin private does not implement OnQuestFail\r\n" +
        "[ 04:50:30.0031122 | SPL ] Loading plugin HuntMusicWorld\r\n" +
        "[ 04:50:30.0041122 | SPL ] Found cD3DRender::isD3D12 at 0x000111\r\n" +
        "[ 04:50:30.0051122 | SPL ] Initialized D3D11\r\n";

    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--runtime-fixture")
        {
            // Tests.exe only. Read one private root without consulting global
            // registry locations or modifying any installed runtime.
            Console.WriteLine(BootPrerequisites.ProbeRoots(new System.Text.StringBuilder(),
                new System.Collections.Generic.List<string>(), Path.GetFullPath(args[1]), new string[4]));
            return;
        }
        BootPrerequisitesTests.Run();
        BootEventsTests.Run();
        BootLuaEngineTests.Run();
        RepairTests.Run();
        var fail = BootLog.Parse(Header+Fail);
        Require(fail.MissingHost && fail.Revision == "421810" && !fail.HasCore && fail.Seen.Count == 1, "host error sample");
        foreach (string code in new[]{"0x80008083", "2147516547", "-2147450749"})
            Require(BootLog.Parse(Header+Fail.Replace("-2147450749",code)).MissingHost, "host status " + code);
        Require(!BootLog.Parse(Fail.Replace("-2147450749", "-2147450730")).MissingHost, "different code");
        Require(!BootLog.Parse(Fail.Replace("-2147450749", "0x80008083abcdef")).MissingHost, "oversized code");
        var ok = BootLog.Parse(Header+Fail+Header+Normal);
        Require(ok.HasCore && ok.Error == null && !ok.MissingHost && ok.Seen.Count == 5, "session restart");
        Require(!ok.ToString().Contains("private") && !ok.ToString().Contains("D3D12") && ok.ToString().Contains("D3D11"), "stage allowlist");
        var trace = BootLog.TraceSummary("2026-12-28 01:11:10.123 pid=123 thread=1 epoch=0 load old\n"+
            "2026-12-28 04:53:30.123 pid=456 thread=1 epoch=0 load trace AutoReady=True HuntMusicMain=True private\n"+
            "2026-12-28 04:53:36.111 pid=456 thread=3 epoch=0 startup-local\n"+
            "2026-12-28 04:53:36.122 pid=123 thread=1 epoch=0 screen\n");
        Require(trace.Contains("PID 456") && !trace.Contains("screen") && !trace.Contains("private") && trace.Contains("startup-local"),"latest PID");
        var partial = new BootInstall(@"D:\private");
        partial.Spl.Add("未确认 .NET 8 x64");
        var dependencies = new BootEnvironment(DesktopState.Missing, "测试数据");
        var report = BootReport.Assemble(partial, fail, dependencies, null, null);
        Require(report.Warning && report.Title.Contains("0x80008083") && report.Body.Contains("桌面运行时") && !report.Body.Contains("private"), "advice");
        partial.Lua.Add("检测到 LuaEngine.dll。请备份并临时停用 LuaEngine，复测后反馈。");
        var both = BootReport.Assemble(partial, fail, dependencies, null, null);
        Require(both.Title.Contains("0x80008083") && both.Body.Contains("LuaEngine") && both.Body.Contains("star-highs"), "two issues");
        report = BootReport.Assemble(partial, ok, dependencies, null, null);
        Require(report.Warning && report.Title.Contains("LuaEngine"), "LuaEngine warning");
        var missing = BootLog.Parse(Header+"[ 05:37:45.3030627 | SPL ] Failed to initialize hostfxr: 0x80008096\r\n");
        Require(BootReport.Assemble(partial,missing,dependencies,null,null).Body.Contains("未解析到所需框架"),"missing framework");
        if (args.Contains("--render"))
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            RepairTests.Render();
            using (var f = new BootWindow(null))
            {
                f.ShowInTaskbar = false;
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-25000,-25000);
                f.Show();
                f.ShowReport(report);
                Application.DoEvents();
                using (var b = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(b, new Rectangle(Point.Empty,b.Size));
                    b.Save("report.png");
                }
                f.Close();
            }
        }
        Console.WriteLine("PASS prerequisites, Windows crash events, host error sample, re-launch, privacy, session filtering, recommendations");
    }
}
