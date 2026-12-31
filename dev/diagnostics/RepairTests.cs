using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Test doubles only. No real network request, UAC, installer, registry write
// or changes to the machine's .NET installation are needed to package a build.
internal static class RepairTests
{
    static void Check(bool ok, string test)
    {
        if (!ok) throw new Exception("Repair: " + test);
    }

    static void Refused(Action operation, string test)
    {
        try { operation(); }
        catch (RepairError) { return; }
        throw new Exception("Did not reject " + test);
    }

    static BootInstall Full() => new BootInstall(@"C:\never-print") {
        ExactMain=true, ExactConfig=true, ExactCore=true, ExactBootstrap=true,
        ExactWinmm=true, ExactPlayer=true, ExactVersion=true
    };
    static StartupFailure Start(string stage = "path", string code = "80008083") =>
        StartupFailure.Parse(new[] { "--startup", stage, code });

    static void Eligibility()
    {
        Check(Start() != null && Start("init", "8000809A").Code == "0x8000809A", "valid failure");
        foreach (string stage in new[] { "load", "delegate", "init", "path" }) Check(Start(stage)!=null, "stage "+stage);
        foreach (string stage in new[] { "", "Path", "load ", "--report", "path\n", @"..\bad" })
            Check(Start(stage)==null, "reject stage");
        foreach (string code in new[] { "", "00000000", "0x80008083", "-2147450749", "80008083\n", "8000808G", "8008083", " 0000001" })
            Check(Start("path", code)==null, "reject code");
        Check(StartupFailure.Parse(new[] {"--startup","init","80008096","extra"}) == null, "no extra argument");
        var full = Full();
        var path = Start();
        var init = Start("init","80008096");
        foreach (DesktopState state in Enum.GetValues(typeof(DesktopState)))
        {
            Check(path.CanOffer(full,state) == (state == DesktopState.Missing), "missing host " + state);
            Check(init.CanOffer(full,state) == (state == DesktopState.Missing), "missing framework "+state);
        }
        foreach (var failure in new[] { Start("load"), Start("delegate"), Start("init"), Start("path","80008096"), Start("path","80008082") })
            Check(!failure.CanOffer(full,DesktopState.Missing), "wrong stage/code");
        foreach (Action<BootInstall> change in new Action<BootInstall>[] {
            i=>i.ExactMain=false, i=>i.ExactConfig=false, i=>i.ExactCore=false, i=>i.ExactWinmm=false,
            i=>i.ExactVersion=false, i=>i.ExactPlayer=false, i=>i.ExactBootstrap=false })
        {
            var mixed = Full();
            change(mixed);
            Check(!path.CanOffer(mixed, DesktopState.Missing), "mixed / outdated checker");
        }
        var log = BootLog.Parse("[ 12:12:12 | SPL ] Failed to get hostfxr path: -2147450749");
        log.Written = DateTime.Now.AddDays(-1);
        var missing = new BootEnvironment(DesktopState.Missing, "仅用于测试");
        var offline = BootReport.Assemble(full,log,missing,null,null);
        Check(!offline.OfferInstall && offline.Body.Contains("历史记录") && !offline.Title.Contains("0x80008083"), "old offline log");
        full.Lua.Add("LuaEngine.dll 排查提示");
        var issue = BootReport.Assemble(full,log,new BootEnvironment(DesktopState.Ready,"可用"),null,null,init);
        Check(!issue.OfferInstall && issue.Title.Contains("0x80008096") && issue.Body.Contains("LuaEngine") &&
            !issue.Body.Contains("never-print"), "native failure wins / Lua separate");
        var present = BootReport.Assemble(full,new BootLog(),missing,null,null,path);
        Check(present.OfferInstall && present.Body.Contains("0x80008083"), "current failure without an SPL log");
    }

    static void Resolution(string root)
    {
        var standard = Path.Combine(root,"mock-default");
        var bad = Path.Combine(root,"never-print");
        DesktopState Probe(params string[] values)
        {
            var sources = new string[4];
            values.CopyTo(sources,0);
            var text = new StringBuilder();
            var result = BootPrerequisites.ProbeRoots(text, new List<string>(), standard, sources);
            Check(!text.ToString().Contains(root) && !text.ToString().Contains("never-print"), "root privacy");
            return result;
        }
        Check(Probe()==DesktopState.Missing, "empty root");
        Check(Probe(@"\\never-print\share")==DesktopState.Unverified, "no network roots");
        Check(Probe(bad)==DesktopState.Shadowed, "non-standard root");
        void Image(string path, bool x64=true)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write((ushort)0x5A4D);
                w.BaseStream.Position=60; w.Write(80);
                w.BaseStream.Position=80; w.Write(0x4550); w.Write((ushort)(x64?0x8664:0x14C));
                w.Write((ushort)1);
                w.BaseStream.Position=100; w.Write((ushort)240); w.Write((ushort)0x2022);
                w.BaseStream.Position=104; w.Write((ushort)(x64?0x20B:0x10B));
                w.BaseStream.Position=104+240+16; w.Write(512); w.Write(512);
                w.BaseStream.SetLength(1024);
            }
        }
        const string core="Microsoft.NETCore.App", desktop="Microsoft.WindowsDesktop.App", version="10.0.3";
        string Framework(string name)
        {
            var dir = Path.Combine(standard,"shared",name,version);
            string component = name == core ? "System.Private.CoreLib.dll" : "System.Windows.Forms.dll";
            Image(Path.Combine(dir,component));
            if (name == core)
            {
                Image(Path.Combine(dir,"hostpolicy.dll"));
                Image(Path.Combine(dir,"coreclr.dll"));
            }
            string config = Path.Combine(dir,name+".runtimeconfig.json");
            string json = "{\"runtimeOptions\":{\"tfm\":\"net10.0\"" +
                (name==core ? "" : ",\"rollForward\":\"LatestPatch\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"10.0.3\"}") + "}}";
            File.WriteAllText(config,json);
            const string target = ".NETCoreApp,Version=v10.0/win-x64";
            string deps = "{\"runtimeTarget\":{\"name\":\""+target+"\"},\"targets\":{\""+target+"\":{\""+name+
                ".Runtime.win-x64/"+version+"\":{\"runtime\":{\""+component+"\":{}}}}}}";
            File.WriteAllText(Path.Combine(dir,name+".deps.json"),deps);
            return config;
        }
        var host = Path.Combine(standard,"host","fxr",version,"hostfxr.dll");
        Image(Path.Combine(root,"Program Files (x86)","dotnet","host","fxr",version,"hostfxr.dll"),false);
        Check(Probe()==DesktopState.Missing, "x86 only outside x64 tree");
        Image(host,false);
        Check(Probe()==DesktopState.Damaged, "x86 in x64 root");
        Image(host);
        Framework(core);
        Check(Probe()==DesktopState.Missing, "core only");
        string configPath = Framework(desktop);
        Check(Probe()==DesktopState.Ready, "one valid tree");
        Directory.CreateDirectory(Path.Combine(standard,"shared",desktop,"8.0.23"));
        Check(Probe()==DesktopState.Ready, "host skips a desktop directory without .deps.json");
        using (var partial = File.OpenWrite(host)) partial.SetLength(500);
        Check(Probe()==DesktopState.Damaged, "truncated PE with x64 header");
        Image(host);
        Check(Probe(standard,bad)==DesktopState.Ready, "first complete");
        foreach (var earlier in new[] {
            new[] {bad,standard}, new[] {null,bad,standard}, new[] {null,null,bad,standard}, new[] {null,null,null,bad}
        }) Check(Probe(earlier)==DesktopState.Shadowed, "environment or registry shadow");
        string valid = File.ReadAllText(configPath);
        foreach (var corrupt in new[] { "{", "{\"runtimeOptions\":{\"tfm\":\"net10.0\"", valid.Replace("10.0.3","8.0.3"),
            valid.Replace("LatestPatch","Disable"), valid.Replace(core,desktop), valid.Replace("net10.0", "net11.0") })
        {
            File.WriteAllText(configPath,corrupt);
            Check(Probe()==DesktopState.Damaged, "corrupt metadata");
        }
        File.WriteAllText(configPath,valid);
        using (var held = File.Open(configPath,FileMode.Open,FileAccess.Read,FileShare.None))
            Check(Probe()==DesktopState.Damaged, "unreadable config");
        string depsPath = configPath.Replace("runtimeconfig.json","deps.json");
        File.WriteAllText(depsPath,File.ReadAllText(depsPath).Replace("win-x64","win-x86"));
        Check(Probe()==DesktopState.Damaged, "wrong architecture in .deps.json");
    }

    static void TrustAndFiles(string root)
    {
        Uri official = new Uri(RuntimeRepair.Url);
        RuntimeRepair.CheckResponse(official,200,RuntimeRepair.Bytes);
        RuntimeRepair.CheckResponse(official,200,-1);
        Refused(()=>RuntimeRepair.CheckResponse(official,302,0), "redirect");
        Refused(()=>RuntimeRepair.CheckResponse(official,206,100), "partial response");
        Refused(()=>RuntimeRepair.CheckResponse(official,200,RuntimeRepair.Bytes+1), "oversized response");
        foreach (var url in new[] { RuntimeRepair.Url.Replace("https:","http:"), RuntimeRepair.Url+"?other",
            RuntimeRepair.Url.Replace(".com/",".com.example/"),RuntimeRepair.Url.Replace("x64","x86") })
            Refused(()=>RuntimeRepair.CheckResponse(new Uri(url),200,RuntimeRepair.Bytes), "off-origin URL");
        Refused(()=>RuntimeRepair.Copy(new MemoryStream(new byte[]{1}), Stream.Null, p=>{}, CancellationToken.None), "short stream");
        Refused(()=>RuntimeRepair.CheckDigest(new MemoryStream(new byte[]{1})), "short file");
        Check(MicrosoftTrust.Publisher("Microsoft Corporation",".NET") &&
            !MicrosoftTrust.Publisher("Microsoft Corporation Ltd.",".NET") &&
            !MicrosoftTrust.Publisher("Microsoft Corporation","Unknown") &&
            !MicrosoftTrust.Publisher(null,".NET"), "exact signer attributes");

        string file = null;
        var stage = new RepairFile(root);
        using (stage)
        {
            stage.Write(s=> { file=((FileStream)s).Name; s.WriteByte(1); });
            bool parentLocked = false;
            string parent = Path.GetDirectoryName(file);
            try { Directory.Move(parent,parent+".moved"); } catch (IOException) { parentLocked = true; }
            Check(parentLocked,"parent directory locked across writer-to-reader handoff");
            using (var read = stage.Lock())
            {
                bool locked = false;
                try { using (File.OpenWrite(file)) {} } catch (IOException) { locked = true; }
                Check(locked, "locked against modification");
                locked = false;
                try { File.Move(file,file+".other"); } catch (IOException) { locked = true; }
                Check(locked, "locked against rename");
                stage.Recheck(read);
            }
        }
        Check(stage.Cleaned && !Directory.Exists(Path.GetDirectoryName(file)), "private directory cleanup");
        var swapped = new RepairFile(root);
        using (swapped)
        {
            swapped.Write(s=> { file=((FileStream)s).Name; s.WriteByte(2); });
            File.Move(file,file+".saved");
            File.WriteAllBytes(file,new byte[]{3});
            File.Move(file+".saved",Path.Combine(root,"old-file"));
            Refused(()=>{ using(swapped.Lock()) {} }, "replacement between writing and locking");
        }
        Check(!swapped.Cleaned && File.ReadAllBytes(file)[0]==3, "foreign replacement not deleted");
    }

    static void Flow(string root)
    {
        foreach (string mode in new[] { "ok","ready-before","changed","offline","hash","signature","cancel-download",
            "cancel-check","cancel-handoff","uac","refused","restart","recheck","unreadable","failure" })
        {
            int scans=0, downloads=0, checks=0, signatures=0, launches=0;
            var cts=new CancellationTokenSource();
            var result=RuntimeRepair.Execute(root, cts.Token, p=>{}, ()=>mode!="cancel-handoff", ()=>
            {
                scans++;
                if (scans==3 && mode=="unreadable") throw new IOException("never-print");
                return new BootReport {OfferInstall=mode!="ready-before" && !(mode=="changed" && scans==2),
                    RuntimeReady=mode!="recheck" && scans==3};
            }, (s,p,t)=>
            {
                downloads++;
                if (mode=="offline") throw new WebException("never-print",WebExceptionStatus.ConnectFailure);
                if (mode=="cancel-download") cts.Cancel();
                s.WriteByte(4);
            }, s=>
            {
                checks++;
                if (mode=="hash") RuntimeRepair.CheckDigest(s);
            }, s=>
            {
                signatures++;
                if (mode=="signature") throw new RepairError("signature");
                if (mode=="cancel-check") cts.Cancel();
            }, path=>
            {
                launches++;
                if (mode=="uac") throw new Win32Exception(1223);
                if (mode=="refused") return 1602;
                if (mode=="restart") return 3010;
                if (mode=="failure") return 1603;
                return 0;
            });
            cts.Dispose();
            var expected = mode=="ok" ? RepairState.Verified : mode=="restart" ? RepairState.Restart :
                mode=="changed"||mode=="ready-before" ? RepairState.Changed :
                mode.StartsWith("cancel")||mode=="uac"||mode=="refused" ? RepairState.Cancelled : RepairState.Failed;
            bool launch = new[]{"ok","uac","refused","restart","recheck","unreadable","failure"}.Contains(mode);
            Check(result.State==expected && !result.Message.Contains("never-print") && !result.Message.Contains("未完成清理"), "flow " + mode);
            Check(launches==(launch?1:0) && (launch ? scans==3 : scans<=2), "guard and fresh scan " + mode);
            Check(downloads==(mode=="ready-before"?0:1) && downloads>=checks && checks>=signatures && signatures>=launches,
                "order " + mode);
        }
        foreach (var code in new[] { 1223,1602,unchecked((int)0x800704C7),unchecked((int)0x80070642) })
            Check(RepairResult.FromExit(code,true).State==RepairState.Cancelled, "cancellation status");
        foreach (var code in new[] { 3010,1641,unchecked((int)0x80070BC2) })
            Check(RepairResult.FromExit(code,true).State==RepairState.Restart, "restart status");
    }

    internal static void Run()
    {
        Eligibility();
        string root = Path.Combine(Directory.GetCurrentDirectory(),"repair-test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Resolution(root);
            TrustAndFiles(root);
            Flow(root);
        }
        finally { Directory.Delete(root,true); }
        Console.WriteLine("PASS startup eligibility, real parser, same-root metadata, stale/mixed diagnostics, " +
            "locked temporary file, origin and signer policy, cancellation, UAC, reboot and 15 isolated repair flows");
    }

    static IEnumerable<Control> Descendants(Control owner)
    {
        foreach (Control control in owner.Controls)
        {
            yield return control;
            foreach (Control child in Descendants(control)) yield return child;
        }
    }

    static void Capture(BootWindow form, string name, int percent)
    {
        // Exercise text and geometry together offscreen. This does not change
        // the Windows DPI setting or claim a real per-monitor transition.
        if (percent != 100)
        {
            float scale = percent / 100f;
            var controls = Descendants(form).Where(c=>c.Visible && (c is Label || c is TextBox || c is ButtonBase)).ToArray();
            form.SuspendLayout();
            form.AutoScaleMode = AutoScaleMode.None;
            form.Scale(new SizeF(scale,scale));
            foreach (var c in controls) c.Font = new Font(c.Font.FontFamily,c.Font.Size*scale,c.Font.Style);
            form.ResumeLayout(true);
            Application.DoEvents();
        }
        foreach (Control c in Descendants(form).Where(x=>x.Visible))
        {
            Check(c.Left >= 0 && c.Top >= 0 && c.Right <= c.Parent.ClientSize.Width+1 &&
                c.Bottom <= c.Parent.ClientSize.Height+1, name+" "+percent+"% clipped "+c.GetType().Name+" "+c.Text);
            if (c is ButtonBase)
                Check(TextRenderer.MeasureText(c.Text,c.Font).Width <= c.Width, "action text "+percent+"%");
        }
        using (var image = new Bitmap(form.Width,form.Height))
        {
            form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
            image.Save(name+(percent==100?"":"-"+percent)+".png");
        }
    }

    internal static void Render()
    {
        var failure = Start();
        var fixture = Full();
        fixture.Spl.Add("缺少桌面运行时。");
        var report = BootReport.Assemble(fixture,new BootLog { Source="未找到 SharpPluginLoader.log。" },
            new BootEnvironment(DesktopState.Missing,"测试目录"),null,null,failure);
        foreach (int percent in new[] {100,125,150,175,200})
        foreach (bool showDetails in new[] {false,true})
        using (var form = new BootWindow(fixture.Root,failure,report))
        {
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-25000,-25000);
            form.Show();
            Application.DoEvents();
            var controls = form.Controls.OfType<TableLayoutPanel>().Single(x=>x.Visible);
            var buttons = controls.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().ToArray();
            Check(buttons.Length==3 && buttons.All(x=>x.Visible && x.Enabled && x.Bounds.Bottom<=x.Parent.ClientSize.Height),
                "startup actions visible");
            if (showDetails)
            {
                buttons.Single(x=>x.Text=="详细诊断").PerformClick();
                Application.DoEvents();
                var diagnostic = form.Controls.OfType<TableLayoutPanel>().Single(x=>x.Visible);
                var action = diagnostic.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Button>())
                    .Single(x=>x.Text=="一键下载安装");
                Check(action.Visible && action.Enabled && !controls.Visible, "installation available from details");
            }
            Capture(form,showDetails?"startup-details":"startup",percent);
            form.Close();
        }
        Console.WriteLine("PASS missing-runtime prompt and detailed diagnosis, simulated 100/125/150/175/200% text and geometry");
    }
}
