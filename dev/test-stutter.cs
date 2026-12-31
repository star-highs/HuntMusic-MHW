using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

// Only load Perf141, without instantiating the game plugin or a WinForms view.
// The Framework build also exercises a real dual-CLR exchange in one PID.
static class StutterTest
{
    sealed class Side
    {
        const BindingFlags Internal=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
        readonly string name;
        readonly Action<string,string,string> open;
        internal readonly Action Stop;
        internal readonly Action<string,long,int,long> Mark;
        internal readonly Func<bool> Enabled,Detailed;
        internal readonly Func<long> Start;
        internal Side(string path,string name)
        {
            this.name=name;
            var t=Assembly.Load(File.ReadAllBytes(path)).GetType("Perf141",true);
            T Bind<T>(string method) where T:Delegate =>
                (T)(t.GetMethod(method,Internal)??throw new MissingMethodException(t.FullName,method)).CreateDelegate(typeof(T));
            open=Bind<Action<string,string,string>>("Open");
            Stop=Bind<Action>("Stop");
            Mark=Bind<Action<string,long,int,long>>("Mark");
            Enabled=Bind<Func<bool>>("get_Enabled");
            Detailed=Bind<Func<bool>>("get_Detailed");
            Start=Bind<Func<long>>("get_Start");
        }
        internal void Open()=>open(game,local,name);
        internal void CheckMode(bool enabled,bool detailed=false)
        {
            Check(Enabled()==enabled && Detailed()==detailed && (Start()>0)==enabled,name+" monitor mode");
        }
    }

    static Side player,world=null;
    static string game,local,marker;
    static long Ago(int ms)=>Stopwatch.GetTimestamp()-ms*Stopwatch.Frequency/1000;
    static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
    static void Until(Func<bool> ok,string label,int ms=9000)
    {
        var timer=Stopwatch.StartNew();
        while(!ok())
        {
            if(timer.ElapsedMilliseconds>=ms)throw new TimeoutException(label);
            Thread.Sleep(25);
        }
    }
    static string[] Files()=>Directory.GetFiles(local,"*",SearchOption.AllDirectories);
    static bool Closed(string path)
    {
        try{using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None))return true;}
        catch(IOException){return false;}
    }
    static string Read(string path)
    {
        using var stream=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        using var reader=new StreamReader(stream);
        return reader.ReadToEnd();
    }
    static void Stop()
    {
        world?.Stop();
        player?.Stop();
    }
    static void Modes()
    {
        foreach(var value in new[]{null,"trace-only","off","","perf-typo","trace"+new string(' ',90)})
        {
            if(value!=null)File.WriteAllText(marker,value);
            foreach(var side in new[]{player,world})
            {
                side.Open();
                side.CheckMode(false);
                side.Mark("render",Ago(180),1,0);
                side.Stop();
            }
        }
        Check(Files().Length==0,"disabled modes created files");
    }
    static void Perf()
    {
        File.WriteAllText(marker,"perf");
        player.Open();world.Open();
        player.CheckMode(true,true);world.CheckMode(true,true);
        player.Mark("menu",0,0,0);
        player.Mark("capture",Ago(55),17,4096);
        world.Mark("render",Ago(75),6,0);
        Stop();
        Until(()=>Files().Length==4 && Files().All(Closed),"perf CSV writers did not finish");
        var files=Files();
        string dir=Path.Combine(local,"HuntMusic","MHW","performance");
        Check(Directory.GetDirectories(dir).Length==1 && files.All(f=>f.EndsWith(".csv")),"unexpected perf outputs");
        string Csv(string name)=>Read(files.Single(p=>Path.GetFileName(p)==name+"0.csv"));
        var p=Csv("player");
        var w=Csv("world");
        Check(p.StartsWith("ticks,event,duration,number,value") && p.Contains(",menu,") &&
              p.Contains(",capture,") && w.Contains(",render,") && !w.Contains(",capture,"),"perf compatibility");
    }

    static string Logs=>Path.Combine(local,"HuntMusic","MHW","stutters");
    const string Secret="private_canary_31";
    const long SecretValue=7336847123456L;
    static void Start(string mode="trace",bool worldFirst=false)
    {
        File.WriteAllText(marker,mode+"\r\n");
        if(worldFirst)world.Open();
        player.Open();
        if(!worldFirst)world.Open();
        player.CheckMode(true);world.CheckMode(true);
    }
    static void Frame(int epoch=7,int delay=15)
    {
        Thread.Sleep(delay);
        world.Mark("sample",world.Start(),epoch,0);
        world.Mark("render",world.Start(),epoch,0);
    }
    static void Warm(int epoch=7)
    {
        world.Mark("epoch",0,epoch,0);
        for(int i=0;i<12;i++)Frame(epoch);
    }

    readonly struct Row
    {
        public readonly long us,duration,number,value;
        public readonly string side,tag;
        public Row(string line)
        {
            string[] fields=line.Split(',');
            Check(fields.Length==6,"CSV column count");
            us=long.Parse(fields[0]);side=fields[1];tag=fields[2];
            duration=long.Parse(fields[3]);number=long.Parse(fields[4]);value=long.Parse(fields[5]);
            // World can publish into the shared map before the Player starts.
            Check(us>=-10000000 && duration>=0 && (side=="world"||side=="player"||side=="monitor") &&
                  Regex.IsMatch(tag,"^[a-z][a-z0-9_]*$"),"unexpected stutter row");
        }
    }
    static string Log()
    {
        if(!Directory.Exists(Logs))return "";
        var paths=Directory.GetFiles(Logs,"*.log");
        Check(paths.Length<=1,"more than one light log in a process");
        return paths.Length==0?"":Read(paths[0]);
    }
    static Row[] Finish(bool tailDone=false)
    {
        Stop();
        player.CheckMode(false);world?.CheckMode(false);
        Until(()=>Files().Length==1 && Log().Contains(tailDone?",monitor,tail,":",monitor,exit,") &&
              Closed(Files().Single()),"writer did not finish and close one light log");
        var text=Log();
        Check(!text.Contains(Secret) && !text.Contains(SecretValue.ToString()) &&
              !text.Contains(game) && !text.Contains(local) && !text.Contains(Directory.GetCurrentDirectory()),
              "unexpected private text or unknown event data");
        var lines=text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        Check(lines.Length>2 && lines[0].StartsWith("#"),"log preamble");
        Check(Regex.IsMatch(text,@"# incident 1 local=\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}"),"missing local incident time");
        var csv=lines.Where(line=>!line.StartsWith("#")).ToArray();
        Check(csv[0]=="us,side,event,duration_us,number,value","CSV header");
        return csv.Skip(1).Select(line=>new Row(line)).ToArray();
    }

    // Reproduce precise start-to-start intervals. Sleep until the intended
    // callback instead of interpreting Windows timer granularity as frame time.
    static void Cadence(int epoch,int fps,int frames)
    {
        long first=Stopwatch.GetTimestamp();
        for(int i=0;i<frames;i++)
        {
            long start=first+i*Stopwatch.Frequency/fps;
            long wait=start-Stopwatch.GetTimestamp();
            if(wait>0)Thread.Sleep(1+(int)(1000*wait/Stopwatch.Frequency));
            Check(start>Ago(32),"host scheduling delayed the test callback by 32 ms");
            world.Mark("render",start,epoch,0);
        }
    }
    static void Quiet()
    {
        Start("trace",true);
        Warm();
        player.Mark("menu",0,0,0);
        player.Mark("switch",0,12,2);
        // Startup can include more than one slow asynchronous screenshot.
        player.Mark("capture",Ago(275),100,10000);
        player.Mark("capture",Ago(211),101,9000);
        world.Mark("texture_load",Ago(4),100,1);
        Thread.Sleep(1250);
        Check(Files().Length==0,"first asynchronous previews triggered during warm-up");
        Warm(8);
        // First visible frame of a new epoch, even without a separate epoch mark.
        Thread.Sleep(145);
        for(int i=0;i<10;i++)Frame(9);
        world.Mark("device",0,9,0);
        Frame(9,110);
        for(int i=0;i<10;i++)Frame(9);
        Thread.Sleep(1200);
        Check(Files().Length==0,"quest or device transition wrote a log");
        player.Mark("focus",0,0,0);
        for(int i=0;i<5;i++)Frame(9,95);
        player.Mark("focus",0,1,0);
        Frame(9,100);
        Cadence(10,30,21);
        Thread.Sleep(1300);
        Check(Files().Length==0,"steady playback, focus, renderer or epoch change wrote a log");
        Stop();
        player.CheckMode(false);world.CheckMode(false);
        Thread.Sleep(200);
        Check(Files().Length==0,"quiet shutdown wrote a log");
    }

    static void Gap()
    {
        Start();
        Warm();
        player.Mark("menu",0,0,0);
        player.Mark("switch",0,17,2);
        foreach(var side in new[]{player,world})
        {
            side.Mark(Secret,0,11,SecretValue);
            side.Mark("menu\nhttps://example.invalid/"+Secret,Ago(17),12,SecretValue);
        }
        player.Mark("capture",Ago(14),31,4096);
        world.Mark("texture_load",Ago(7),31,2);
        Frame(7,135);
        Frame();
        Until(()=>Log().Contains(",incident,"),"initial spike was not saved promptly");
        Until(()=>Closed(Files().Single()),"log remained locked between batches",1000);
        player.Mark("close",0,0,0);
        Until(()=>Log().Contains(",player,close,"),"post-spike action missing from tail");
        Check(Regex.Matches(Log(),",incident,").Count==1,"multiple incidents for a single spike");
        // End the first recording window, reconnect the World in the same
        // process, and deliver a slow update. Both windows share one file.
        world.Stop();world.CheckMode(false);
        world.Open();world.CheckMode(true);
        Warm(8);
        world.Mark("sample",Ago(53),8,0);
        Until(()=>Regex.Matches(Log(),",incident,").Count==2,"second window lost on World reconnect");
        var rows=Finish();
        Check(rows.Count(x=>x.tag=="incident")==2 &&
              rows.Any(x=>x.tag=="incident" && x.duration>=100000 && x.number==1 && x.value==1) &&
              rows.Any(x=>x.tag=="incident" && x.duration>=52000 && x.number==3 && x.value==2) &&
              rows.Any(x=>x.tag=="sample" && x.side=="world" && x.duration>=52000),"gap and update peaks");
        var first=rows.First(x=>x.tag=="incident");
        var tail=rows.Single(x=>x.tag=="tail");
        Check(tail.us-first.us>=4900000 && tail.us-first.us<8000000,"five-second recording tail");
        Check(rows.Any(x=>x.tag=="gap" && x.side=="world" && x.duration>=100000),"render gap");
        Check(rows.Any(x=>x.side=="player" && x.tag=="menu") &&
              rows.Any(x=>x.side=="player" && x.tag=="switch" && x.number==17 && x.value==2) &&
              rows.Any(x=>x.side=="player" && x.tag=="capture" && x.number==31 && x.value==4096) &&
              rows.Any(x=>x.side=="world" && x.tag=="texture_load" && x.number==31 && x.value==2),
              "missing actions from the rolling history");
        Check(rows.Any(x=>x.tag=="game" && x.value>0) && rows.Any(x=>x.tag=="web" && x.number==0),
              "initial process resources");
    }

    static void Callback()
    {
        Start("light",true);
        Warm();
        // Backdate a single measured callback without creating an actual frame gap.
        world.Mark("render",Ago(45),7,0);
        Until(()=>Log().Contains(",incident,"),"slow callback was not recorded");
        var rows=Finish();
        Check(rows.Any(x=>x.tag=="render" && x.side=="world" && x.duration>=44000) &&
              rows.Any(x=>x.tag=="incident" && x.duration>=44000),"isolated render callback duration");
        Check(!rows.Any(x=>x.tag=="gap"),"callback fabricated a frame gap");
    }

    static void Burst()
    {
        Start();
        Warm();
        Cadence(7,25,15);
        Until(()=>Log().Contains(",incident,"),"cluster of 40 ms frames missed");
        var rows=Finish();
        Check(rows.Any(x=>x.tag=="incident" && x.duration>=39000 && x.duration<50000),
              "burst did not isolate sub-50 ms intervals");
    }

    static void Sustained()
    {
        Start();
        Warm();
        var clock=Stopwatch.StartNew();
        int count=0;
        while(clock.ElapsedMilliseconds<6300){Frame(7,85);count++;}
        var rows=Finish();
        int incidents=rows.Count(x=>x.tag=="incident");
        Check(incidents==1 && rows.Any(x=>x.tag=="gap" && x.duration>=70000),
              "sustained slowdown should be grouped");
        var resources=rows.Where(x=>x.tag=="game").Select(x=>x.us).OrderBy(t=>t).ToArray();
        Check(resources.Length>=2 && resources.Length<=3,"unexpected sample count");
        for(int i=1;i<resources.Length;i++)Check(resources[i]-resources[i-1]>=4000000,"high-frequency process poll");
        Check(rows.Any(x=>x.tag=="game_cpu" && x.number>=4000) && rows.Any(x=>x.tag=="web" && x.number==0),
              "process interval and WebView count");
        Check(rows.Any(x=>x.tag=="exit"),"shutdown lost the active window");
        Console.WriteLine($"  slow frames={count}, incidents={incidents}, process samples={resources.Length}");
    }

    static void Disconnect()
    {
        File.WriteAllText(marker,"trace");
        world.Open();world.CheckMode(true);
        Warm();
        Frame(7,120);
        Thread.Sleep(1150);
        Check(Files().Length==0,"World must never open a feedback log");
        world.Stop();
        world.CheckMode(false);
        world.Mark("render",Ago(90),7,0);
        player.Open();
        player.CheckMode(true);
        player.Stop();
        player.CheckMode(false);
        player.Mark("capture",Ago(150),1,1);
        Thread.Sleep(200);
        Check(Files().Length==0,"orphaned writer after Stop");
    }

    static void Retention()
    {
        // Synthetic fixtures in this test's empty local directory only.
        Directory.CreateDirectory(Logs);
        const string magic="# HuntMusic-MHW stutter 1\n";
        for(int i=0;i<9;i++)File.WriteAllText(Path.Combine(Logs,$"HM-stutter-20000101-000000-{i:x8}.log"),magic);
        string foreign=Path.Combine(Logs,"HM-stutter-20000101-000000-eeeeeeee.log");
        string renamed=Path.Combine(Logs,"HM-stutter-saved.log");
        File.WriteAllText(foreign,"unrelated file");
        File.WriteAllText(renamed,magic);
        var saved=Files();
        File.WriteAllText(marker,"trace");
        player.Open();player.CheckMode(true);
        Thread.Sleep(5250);
        player.Mark("capture",Ago(204),50,4096);
        Thread.Sleep(1120);
        Check(Files().Length==saved.Length,"first delayed browser preview triggered on its own");
        player.Mark("capture",Ago(183),51,8192);
        player.Stop();
        string NewLog()=>Files().Except(saved).SingleOrDefault();
        Until(()=>NewLog()!=null && Read(NewLog()).Contains(",monitor,exit,") && Closed(NewLog()) &&
              Files().Length==10,"failed to flush a pending incident and prune managed logs at shutdown");
        string log=Read(NewLog());
        Check(log.Contains(",player,capture,") && log.Contains(",monitor,exit,") &&
              Regex.IsMatch(log,@",monitor,incident,\d+,6,1"),"isolated Player capture and final event");
        Check(Files().Length==10 && Read(foreign)=="unrelated file" && Read(renamed)==magic,
              "expected eight managed logs and two protected fixtures");
    }

    static void Replacement()
    {
        File.WriteAllText(marker,"trace");
        player.Open();player.CheckMode(true);
        player.Mark("ui_gap",Ago(135),0,0);
        Until(()=>Regex.IsMatch(Log(),@",monitor,incident,\d+,5,1") && Closed(Files().Single()),
              "early UI stall missing or log locked");
        // Simulate a tester moving the report and placing an unrelated
        // file of identical length at its old path. Neither may be modified.
        var original=Files().Single();
        string moved=Path.Combine(local,"retained.sample");
        string before=Read(original);
        string unrelated=new string('z',File.ReadAllBytes(original).Length);
        File.Move(original,moved);
        File.WriteAllText(original,unrelated);
        player.Mark("close",0,0,0);
        player.Stop();
        Until(()=>Directory.GetFiles(Logs,"*.log").Any(file=>file!=original &&
              Read(file).Contains(",monitor,exit,") && Regex.IsMatch(Read(file),@",monitor,incident,\d+,5,1") &&
              Closed(file)),"fresh standalone report after file replacement");
        Check(Read(moved)==before && Read(original)==unrelated,"changed a file no longer owned by the writer");
    }

#if FRAMEWORK
    // Run the .NET 8 test DLL as an app in this dedicated Framework process.
    // hostfxr is loaded from the x64 runtime used to compile the tests.
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern IntPtr LoadLibraryW(string path);
    [DllImport("hostfxr.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int hostfxr_main_startupinfo(int count,
        [MarshalAs(UnmanagedType.LPArray,ArraySubType=UnmanagedType.LPWStr)]string[] argv,
        string hostPath,string dotnetRoot,string appPath);
    static void Framework(string worldFile,string hostfxr)
    {
        Check(Environment.Version.Major==4,"Player test must run on .NET Framework");
        File.WriteAllText(marker,"trace");
        player.Open();player.CheckMode(true);
        player.Mark("focus",0,1,0);
        player.Mark("menu_key",0,1,0);
        player.Mark("menu",0,0,0);
        player.Mark("branch",0,2,0);
        player.Mark("size",0,1616,909);
        Thread.Sleep(20);
        player.Mark("capture",Ago(14),31,82010);
        player.Mark("compare",Ago(1),31,0);
        player.Mark("publish",Ago(2),31,82010);
        player.Mark("switch",0,17,2);
        string exe=Assembly.GetExecutingAssembly().Location;
        var args=new[]{exe,"send-world",worldFile};
        string root=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(hostfxr),"../../.."));
        Check(LoadLibraryW(hostfxr)!=IntPtr.Zero,"load installed hostfxr");
        int result=hostfxr_main_startupinfo(args.Length,args,exe,root,Path.GetFullPath("stutter.dll"));
        Check(result==0,"CoreCLR World host returned "+result);
        Until(()=>Log().Contains(",incident,"),"Framework Player missed CoreCLR World events");
        player.Mark("close",0,0,0);
        Until(()=>Log().Contains(",monitor,tail,"),"dual CLR tail");
        var rows=Finish(true);
        Check(rows.Any(x=>x.side=="player" && x.tag=="menu") &&
              rows.Any(x=>x.side=="player" && x.tag=="switch") &&
              rows.Any(x=>x.side=="player" && x.tag=="capture" && x.number==31) &&
              rows.Any(x=>x.side=="world" && x.tag=="texture_load" && x.number==31) &&
              rows.Any(x=>x.side=="world" && x.tag=="gap" && x.duration>=100000),
              "dual CLR actions and render gap");
    }
#else
    static void SendWorld(string file)
    {
        Check(Environment.Version.Major==8,"World test must run on .NET 8");
        game=Path.GetFullPath("framework/game");
        local=Path.GetFullPath("framework/local");
        world=new Side(file,"world");
        world.Open();world.CheckMode(true);
        Warm();
        world.Mark("texture_load",Ago(12),31,2);
        world.Mark("sample",Ago(2),7,0);
        world.Mark("verse",0,7,0);
        Frame(7,130);
        Frame();
    }

    static void Cost()
    {
        void Frames(int count)
        {
            for(int i=0;i<count;i++)
            {
                world.Mark("sample",world.Start(),1,0);
                world.Mark("render",world.Start(),1,0);
            }
        }
        const int Count=8192;
        foreach(var mode in new[]{"off","trace"})
        {
            File.WriteAllText(marker,mode);
            world.Open();world.CheckMode(mode=="trace");
            Frames(512);
            long before=GC.GetAllocatedBytesForCurrentThread();
            long t=Stopwatch.GetTimestamp();
            Frames(Count);
            double ns=(Stopwatch.GetTimestamp()-t)*1e9/(Count*Stopwatch.Frequency);
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            Console.WriteLine($"  {mode} {Count} sample/render pairs, {ns:F1} ns/pair, {bytes} managed bytes");
            Check(bytes==0,"World observations allocated during the hot loop");
            world.Stop();
        }
        Check(Files().Length==0,"World cost test created files");
    }
#endif

    static int Main(string[] args)
    {
        string scenario=args[0];
        try
        {
#if !FRAMEWORK
            if(scenario=="send-world"){SendWorld(args[1]);return 0;}
#endif
            var root=Path.GetFullPath(scenario);
            Check(!Directory.Exists(root),"use a fresh test directory");
            game=Path.Combine(root,"game");
            local=Path.Combine(root,"local");
            marker=Path.Combine(game,"nativePC","HuntMusicMod","quest-diagnostics.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(marker));
            Directory.CreateDirectory(local);
            player=new Side(args[1],"player");
#if FRAMEWORK
            Framework(args[2],args[3]);
#else
            world=new Side(args[2],"world");
            switch(scenario)
            {
                case "modes": Modes();break;
                case "perf": Perf();break;
                case "quiet": Quiet();break;
                case "gap": Gap();break;
                case "callback": Callback();break;
                case "burst": Burst();break;
                case "sustained": Sustained();break;
                case "disconnect": Disconnect();break;
                case "retention": Retention();break;
                case "replace": Replacement();break;
                case "cost": Cost();break;
                default: throw new ArgumentException("unknown case "+scenario);
            }
#endif
            Console.WriteLine("PASS stutter "+scenario);
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e.GetBaseException());return 1;}
        finally{Stop();}
    }
}
