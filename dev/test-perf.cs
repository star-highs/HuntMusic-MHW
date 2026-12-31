// Windows-only laboratory test. Runs an unmodified Player DLL and real WebView2
// using test-switch-webview.cs's local HTML, request interceptor and silent WAV.
// A 60 Hz reader acknowledges the production memory map. GDI+ decodes the JPEG
// into a reusable bitmap, it does NOT emulate a game frame or a GPU upload.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Thread=System.Threading.Thread;
using Interlocked=System.Threading.Interlocked;

class PerfBench {
    [STAThread]static void Main(string[] args){
        Console.OutputEncoding=Encoding.UTF8;
        Application.EnableVisualStyles();
        using(var context=new Control()){
            _=context.Handle;
            EventHandler run=null;
            run=async (o,e)=>{
                Application.Idle-=run;
                try{
                    CoreWebView2Environment.SetLoaderDllFolderPath(Environment.CurrentDirectory);
                    SwitchWebView.timeline=args.Length>4&&args[4]=="1";
                    SwitchWebView.qhd=args.Length>5&&args[5]=="1";
                    SwitchWebView.probeStall=args.Length>6&&args[6]=="1";
                    SwitchWebView.light=args.Length>7&&args[7]=="1";
                    await SwitchWebView.Bench(int.Parse(args[0]),int.Parse(args[1]),args[2],args[3]=="1");
                }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
                finally{Application.ExitThread();}
            };
            Application.Idle+=run;Application.Run();
        }
    }
}

partial class SwitchWebView {
    static readonly long Hz=Stopwatch.Frequency;
    static long Now()=>Stopwatch.GetTimestamp();
    static double Ms(long ticks)=>Math.Round(ticks*1000.0/Hz,3);
    static readonly Dictionary<int,CoreWebView2Environment> envs=new Dictionary<int,CoreWebView2Environment>();
    static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16*1024*1024};
    static readonly List<object> results=new List<object>();
    static readonly List<object> residency=new List<object>();
    static object CallPanel(string name)=>panel.GetType().GetMethod(name,All).Invoke(panel,null);
    static object GetPanel(string name)=>panel.GetType().GetField(name,All).GetValue(panel);
    static Form panel;
    static IntPtr game;
    static int shown;
    static bool warming=true;
    static MemoryMappedViewAccessor map;
    static volatile bool done,enabled=true;
    static volatile Stats stats;
    static long firstAck;
    static long started;
    static string playerHash;
    static volatile Exception readerError;
    static int pending;
    static int opened,live,peak;
    // Additional lab-only correlation. No game hooks or per-callback I/O.
    // All writes (including posted reader probes) run on the harness UI thread.
    internal static bool timeline,qhd,probeStall,light;
    struct Interval {
        internal string kind;
        internal long start,end;
        internal int view;
    }
    static void Phase(string kind,long start=0,int view=0,long end=0){
        var s=stats;
        if(!timeline||s==null)return;
        if(end==0)end=Now();
        s.marks.Add(new Interval{kind=kind,start=start==0?end:start,end=end,view=view});
    }
    static void DumpIntervals(Stats s,string name,long zero){
        if(!timeline)return;
        using(var f=new StreamWriter("timeline.csv",true,new UTF8Encoding(false))){
            if(f.BaseStream.Length==0)f.WriteLine("scene,kind,view,start_ms,end_ms");
            foreach(var r in s.marks)
                f.WriteLine(FormattableString.Invariant($"{name},{r.kind},{r.view},{Ms(r.start-zero):F3},{Ms(r.end-zero):F3}"));
        }
    }

    sealed class Stats{
        internal List<Interval> marks=timeline?new List<Interval>(4096):null;
        // Each list has just one writer. Readers access a finished set only.
        internal List<double> ui=new List<double>(),decode=new List<double>(),open=new List<double>(),clock=new List<double>(),
            wait=new List<double>(),raf=new List<double>(),input=new List<double>(),publish=new List<double>();
        internal int dirty,imgs,qqPages,switches;internal long bytes;internal int peakLive;
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWaitableTimerEx(IntPtr a,string n,uint flags,uint rights);
    [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr h,ref long due,int period,IntPtr fn,IntPtr arg,bool resume);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    static void Reader(){
        var timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);
        try{
            int id=0;
            long start=Now(),lastUI=0;Stats previous=null;
            Bitmap canvas=null;
            try{
                for(long frame=1;!done;frame++){
                    long target=start+frame*Hz/60;
                    long due=-Math.Max(1,(target-Now())*10000000/Hz);
                    if(timer!=IntPtr.Zero&&SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false))WaitForSingleObject(timer,35);
                    else Thread.Sleep(Math.Max(1,(int)(-due/10000)));
                    long t=Now();
                    if(t>target+Hz/60)frame=(t-start)*60/Hz;
                    if(done)break;
                    var record=stats;
                    if(Interlocked.Exchange(ref pending,1)==0){
                        panel.BeginInvoke(new Action(()=>{
                            long now=Now();
                            if(record!=null&&record==stats){
                                if(record==previous){
                                    record.ui.Add(Ms(now-lastUI));
                                    if(timeline)Phase("gap",lastUI,0,now);
                                }
                                if(timeline)Phase("queue",t,0,now);
                                record.wait.Add(Ms(now-t));
                            }
                            previous=record;lastUI=now;
                            Interlocked.Exchange(ref pending,0);
                        }));
                    }
                    if(!enabled){map.Write(0,0L);map.Write(20,0);id=0;continue;}
                    map.Write(0,t);
                    int n=map.ReadInt32(16);
                    if(n==0){id=0;map.Write(20,0);continue;}
                    if(n!=id){
                        System.Threading.Thread.MemoryBarrier();
                        int size=map.ReadInt32(44);
                        if(size<=0||size>=1900)continue;
                        byte[] name=new byte[size];map.ReadArray(48,name,0,size);
                        string file=Encoding.UTF8.GetString(name);
                        if(map.ReadInt32(16)!=n||!Path.GetFileName(file).StartsWith("HMPanel22-")||!File.Exists(file))continue;
                        long bytes;
                        long queued=map.ReadInt64(8);
                        long a=Now();
                        try{
                            using(var fs=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                                bytes=fs.Length;
                                using(var img=Image.FromStream(fs,false,false)){
                                    if(canvas==null||canvas.Width!=img.Width||canvas.Height!=img.Height){
                                        canvas?.Dispose();
                                        canvas=new Bitmap(img.Width,img.Height,PixelFormat.Format32bppPArgb);
                                    }
                                    using(var g=Graphics.FromImage(canvas))g.DrawImageUnscaled(img,0,0);
                                    if(overlayGuard){
                                        // A flat fixture swatch, never the image itself, checks
                                        // that the first and last visible changes reached the reader.
                                        var pixel=canvas.GetPixel(32,32);
                                        overlayRead=pixel.R>190&&pixel.B<100?1:pixel.B>190&&pixel.R<100?2:0;
                                    }
                                }
                            }
                        }catch(IOException)when(map.ReadInt32(16)!=n){continue;}
                        if(record!=null){
                            record.imgs++;record.bytes+=bytes;
                            record.decode.Add(Ms(Now()-a));
                            if(a>=queued)record.publish.Add(Ms(a-queued));
                        }
                        if(n!=map.ReadInt32(16))continue;
                        id=n;
                    }
                    long ack=Now();
                    int bars=map.ReadInt32(1952);
                    map.Write(2004,barsAck&&bars!=0&&(bars&1)==0&&ack-map.ReadInt64(2040)<Hz/2?id:0);
                    map.Write(20,id);map.Write(24,ack);
                    if(map.ReadInt64(2008)==0&&Interlocked.CompareExchange(ref firstAck,ack,0)==0){
                        if(overlayGuard)overlayFirst=overlayRead;
                        Interlocked.Increment(ref shown);
                    }
                }
            }finally{canvas?.Dispose();}
        }catch(Exception ex){readerError=ex;}
        finally{if(timer!=IntPtr.Zero)CloseHandle(timer);}
    }

    static readonly HashSet<WebView2> cancelledSpares=new HashSet<WebView2>();
    static void Observe(WebView2 view){
        // A superseded, still-initializing spare may report E_ABORT. Never
        // disregard initialization failures of the UI or a retained player.
        Intercept(view,(v,error)=>error?.HResult==unchecked((int)0x80004004)&&cancelledSpares.Remove(v));
        opened++;live++;peak=Math.Max(peak,live);
        if(timeline){
            int id=opened;
            Phase("created",0,id);
            view.HandleDestroyed+=(_,e)=>Phase("destroy",0,id);
            view.Disposed+=(_,e)=>Phase("disposed",0,id);
            view.CoreWebView2InitializationCompleted+=(_,e)=>{
                if(!e.IsSuccess)return;
                Phase("ready",0,id);
                view.CoreWebView2.NavigationStarting+=(sender,ev)=>Phase("navigate",0,id);
                view.CoreWebView2.NavigationCompleted+=(sender,ev)=>Phase("navigated",0,id);
            };
        }
        if(stats!=null)stats.peakLive=Math.Max(stats.peakLive,live);
        view.Disposed+=(_,e)=>live--;
        view.CoreWebView2InitializationCompleted+=(_,e)=>{
            if(!e.IsSuccess)return;
            var c=view.CoreWebView2;
            envs[(int)c.BrowserProcessId]=c.Environment;
        };
    }
    static void Message(string s){
        var x=stats;
        if(s=="paint22"||s=="request141"||s.StartsWith("bars36:")||s.StartsWith("hud5:")||s.StartsWith("clock141:")||s.StartsWith("qnext34:")||s.StartsWith("qwarm23:")){
            if(s=="paint22"&&x!=null)x.dirty++;
            if(!warming&&(s.StartsWith("qnext34:")||s.StartsWith("qwarm23:")))return;
            // Fixtures contain no remote cover URLs. The only audio source is a generated silent WAV.
            Call(host,"Command",s,(Action)(()=>{}));
        }else{
            if(s.StartsWith("track10:")&&x!=null)x.switches++;
            if(timeline&&x!=null&&(s.StartsWith("bind:")||s.StartsWith("qroute23:")||s.StartsWith("track10:"))){
                long before=Now();
                Route(s);
                Phase(s.StartsWith("bind:")?"bind":s.StartsWith("qroute23:")?"route":"track",before);
            }else Route(s);
        }
    }
    static void Validate(){
        if(failed!=null)throw failed;
        if(readerError!=null)throw readerError;
        if((bool)Get(host,"off"))throw new Exception("Mirror disabled unexpectedly");
    }
    static async Task Until(Func<bool> condition,int limit=3000){
        long t=Now();
        while(!condition()){
            Validate();
            if(Ms(Now()-t)>limit)throw new Exception("Host timeout access="+Get(host,"access")+" ready="+Get(host,"html27")+" backed="+Get(host,"backed")+" saving="+Get(host,"saving")+" visible="+host.Visible+" screen="+map.ReadInt32(16)+" ack="+map.ReadInt32(20));
            await Task.Delay(6);
        }
    }
    static async Task Open(){
        await Until(()=>map.ReadInt32(16)==0&&map.ReadInt32(20)==0&&!(bool)Get(host,"saving"));
        Interlocked.Exchange(ref firstAck,0);
        var t=Now();
        Set(panel,"wanted",true);Set(host,"closing31",false);
        Call(host,"Fade26",1.0);host.Show();
        Call(host,"Paint22",game,true);CallPanel("Drive27");
        if(enabled){
            await Until(()=>Interlocked.Read(ref firstAck)>0&&(bool)Get(host,"backed"));
            stats?.open.Add(Ms(firstAck-t));
        }else await Task.Delay(45);
        Validate();
    }
    static void Hide(){
        Set(panel,"wanted",false);Set(host,"closing31",true);
        Call(host,"Paint22",game,false);host.Hide();Call(host,"Finish27");
    }

    sealed class Usage{
        public int browsers,processes,renderers,gpus,handles,webHandles;
        public long hostPrivateMiB,webPrivateMiB,allocated;
        public double hostMs,webMs,gpuProcMs,uiMs,systemMs;
        public Dictionary<int,double> cpu=new Dictionary<int,double>();
        public int g0,g1,g2;
    }
    [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")]static extern bool GetThreadTimes(IntPtr t,out long start,out long end,out long k,out long u);
    [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long k,out long u);
    static Usage Snapshot(){
        var u=new Usage{browsers=envs.Count,g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2),
            allocated=AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize};
        using(var proc=Process.GetCurrentProcess()){
            u.hostPrivateMiB=proc.PrivateMemorySize64>>20;u.handles=proc.HandleCount;u.hostMs=proc.TotalProcessorTime.TotalMilliseconds;
        }
        if(GetThreadTimes(GetCurrentThread(),out _,out _,out var k,out var user))u.uiMs=(k+user)/10000.0;
        if(GetSystemTimes(out var idle,out k,out user))u.systemMs=(k+user-idle)/10000.0;
        foreach(var env in envs.Values){
            foreach(var info in env.GetProcessInfos()){
                int id=info.ProcessId;
                if(id<=0||u.cpu.ContainsKey(id))continue;
                try{
                    using(var proc=Process.GetProcessById(id)){
                        double total=proc.TotalProcessorTime.TotalMilliseconds;
                        u.cpu.Add(id,total);u.processes++;u.webMs+=total;
                        u.webHandles+=proc.HandleCount;u.webPrivateMiB+=proc.PrivateMemorySize64;
                        if(info.Kind==CoreWebView2ProcessKind.Renderer)u.renderers++;
                        if(info.Kind==CoreWebView2ProcessKind.Gpu){u.gpus++;u.gpuProcMs+=total;}
                    }
                }catch(ArgumentException){}catch(InvalidOperationException){}
            }
        }
        u.webPrivateMiB>>=20;
        return u;
    }
    static async Task Scene(string name,Func<Task> body){
        Validate();
        await Js("window.qaFrame=[];window.qaInput=[];window.qaAt=0;qaMonitor("+(host.Visible?"true":"false")+")");
        int v=opened,q=players;
        var a=Snapshot();
        var s=stats=new Stats{peakLive=live};
        long t=Now();
        await body();
        var ms=Ms(Now()-t);
        stats=null;
        var b=Snapshot();
        // One reader iteration may have started before the scene ended.
        await Task.Delay(60);
        s.raf=json.Deserialize<List<double>>(await Js("qaMonitor(false);qaFrame"));
        s.input=json.Deserialize<List<double>>(await Js("qaInput"));
        s.qqPages=players-q;
        var err=await Js("errors10.length");
        if(err!="0")throw new Exception("Page errors "+await Js("errors10"));
        Validate();
        // A newly spawned renderer starts at zero. CPU used by processes that
        // exited between snapshots is intentionally excluded.
        double webMs=b.cpu.Sum(p=>p.Value-(a.cpu.TryGetValue(p.Key,out var pre)?pre:0.0));
        var row=new {name,ms,ui=s.ui,enqueue=s.wait,decode=s.decode,latestPulse=s.publish,open=s.open,clock=s.clock,
            raf=s.raf,input=s.input,s.dirty,s.imgs,s.bytes,s.qqPages,s.switches,created=opened-v,live,s.peakLive,
            allocated=b.allocated-a.allocated,hostCPU=Math.Round((b.hostMs-a.hostMs)/ms,3),webCPU=Math.Round(webMs/ms,3),
            uiCPU=Math.Round((b.uiMs-a.uiMs)/ms,3),gpuProcessCPU=Math.Round((b.gpuProcMs-a.gpuProcMs)/ms,3),
            systemCPU=Math.Round((b.systemMs-a.systemMs)/ms,3),
            b.browsers,b.processes,b.renderers,b.gpus,b.hostPrivateMiB,b.webPrivateMiB,b.handles,b.webHandles,
            gc=new[]{b.g0-a.g0,b.g1-a.g1,b.g2-a.g2}};
        results.Add(row);Save();
        DumpIntervals(s,name,t);
        Console.WriteLine("{0}: {1:F0} ms, {2} paint, {3} JPEG ({4:F2} MiB), views +{5}, {6} active, QQ {7}, UI {8}, rAF {9}, opens {10}, clocks {11}",
             name,ms,s.dirty,s.imgs,s.bytes/1048576.0,opened-v,live,s.qqPages,s.ui.Count,s.raf.Count,s.open.Count,s.clock.Count);
    }
    static void Save(){
        var data=new {version=FileVersionInfo.GetVersionInfo("HuntMusicPlayer.dll").ProductVersion,sha256=playerHash,
               browser=CoreWebView2Environment.GetAvailableBrowserVersionString(),cores=Environment.ProcessorCount,qhd,light,
             scene=results,residency};
        File.WriteAllText("result.json",json.Serialize(data),new UTF8Encoding(false));
    }

    const string Setup=@"
        window.qaFrame=[];window.qaInput=[];window.qaAt=0;window.errors10=window.errors10||[];
        window.qaRows=()=>{
            let k=library10();
            const rows=Array.from({length:k==='ne'?500:4},(_,i)=>[
              k==='ne'?String(111111+i):k==='qq'?'0020mock10'+i:'BV1xx411c7m'+String.fromCharCode(68+i),
              '测试曲目 '+i,'测试','1:30',false,'','open']);
            route='list:71';pageData({title:'test',route,rows,cards:[]})
        };
        window.qaPlay=()=>{qaRows();choose(0)};
        window.qaTime=()=>local?engine.currentTime:webSeen&&webRunning36?webTime:0;
        window.qaScroll=ms=>{const target=$('items38'),start=performance.now();
          window.qaDone=false;
          const go=now=>{
             const n=Math.floor((now-start)/320),u=(now-start)%320/320;
             let v=(n%2?1-u:u);
             target.scrollTop=Math.max(0,v*1800);
             if(now-start<ms)requestAnimationFrame(go);
             else {target.scrollTop=310;window.qaDone=true}
          };
          requestAnimationFrame(go)
        };
        window.qaMonitor=on=>{
          if(window.qaID)cancelAnimationFrame(qaID);
          if(!on)return;
          window.qaID=requestAnimationFrame(function tick(){
          const t=performance.now();
          if(!document.hidden&&qaAt>0&&qaFrame.length<18000)qaFrame.push(+(t-qaAt).toFixed(2));
          qaAt=document.hidden?0:t;
          qaID=requestAnimationFrame(tick)
          })
        };
        window.qaClick=()=>{
           const t=performance.now(),before=$('liveMenu').hidden;
           $('liveOpen').click();
           if($('liveMenu').hidden===before)errors10.push('request menu failed to toggle');
           requestAnimationFrame(()=>qaInput.push(+(performance.now()-t).toFixed(2)))
        };
        qaRows()";
    static async Task Next(string cmd="audioCommand('next')"){
        long t=Now();
        var start=await Js("window.qaStream=stream;"+cmd+";stream>qaStream");
        if(start!="true")throw new Exception("Missing switch");
        string elapsed="";
        do{
            if(Ms(Now()-t)>8000)throw new Exception("Playback timeout "+await Js("[library10(),index,local,webTrack,webTime,webSeen,stream,qaStream,errors10]"));
            await Task.Delay(9);
            elapsed=await Js("stream>qaStream&&qaTime()>.04");
        }while(elapsed!="true");
        stats?.clock.Add(Ms(Now()-t));
    }
    static async Task Multi(){
        await Tab("bi");await Tab("qq");await Tab("ne");
        await Js("qaRows()");
        await Task.Delay(500);
    }
    static async Task ReopenScene(string name,int n){
        Hide();await Task.Delay(100);
        for(int i=0;i<2;i++){await Open();await Task.Delay(125);Hide();await Task.Delay(120);}
        await Scene(name,async ()=>{
            for(int i=0;i<n;i++){await Open();await Task.Delay(110);Hide();await Task.Delay(115);}
        });
    }
    static async Task Menu(int n,bool openingOnly){
        await Task.Delay(500);
        await Scene("mirror-idle",()=>Task.Delay(2400));
        await ReopenScene("reopen",n);
        await Open();await Task.Delay(200);
        await Scene("request-menu",async ()=>{
            for(int i=0;i<n;i++){await Js("qaClick()");await Task.Delay(245);}
        });
        if(n%2==1)await Js("qaClick()");
        await Next("qaPlay()");
        await Task.Delay(600);
        if(openingOnly){
            await ReopenScene("reopen-playing",n);
            return;
        }
        await Scene("playing-visible",()=>Task.Delay(4250));
        await Js("panel38(true)");await Task.Delay(400);
        async Task Scroll(){
            await Js("qaScroll("+n*320+")");
            await WaitFor("qaDone&&Math.abs($('items38').scrollTop-310)<1",n*320+6000);await Task.Delay(300);
        }
        await Scene("scroll",Scroll);
        Hide();enabled=false;await Task.Delay(120);await Open();await Task.Delay(240);
        await Scene("local-scroll",Scroll);
        Hide();enabled=true;await Task.Delay(100);await Open();await Task.Delay(260);
        await Scene("scroll-restored",Scroll);
        await Js("panel38(false)");
    }
    static async Task Clips(int n){
        Hide();await Task.Delay(160);
        await Next("qaPlay()");await Task.Delay(320);
        await Scene("closed-playing",()=>Task.Delay(4200));
        await Scene("closed-local-next",async ()=>{
            for(int i=0;i<n;i++){await Next();await Task.Delay(130);}
        });
        await Open();await Task.Delay(400);
        await Scene("visible-local-next",async ()=>{
            for(int i=0;i<n;i++){await Next();await Task.Delay(220);}
        });
        await Multi();
        await Next("qaPlay()");Hide();
        await Scene("three-tabs-playing",()=>Task.Delay(4200));
        await Scene("closed-three-tabs",async ()=>{
            for(int i=0;i<n;i++){await Next();await Task.Delay(130);}
        });
        await Open();
        await Scene("cross-source",async ()=>{
            for(int i=0;i<n;i++){
                await Tab(i%2==0?"bi":"ne");
                await Next("qaPlay()");await Task.Delay(150);
            }
        });
        if(n%2==1)await Tab("ne");
    }
    static async Task QQ(int n){
        var qq=Call(host,"Service10","qq");
        await Tab("qq");
        warming=false;
        await Next("qaPlay()");Hide();await Task.Delay(420);
        await Scene("qq-cold",async ()=>{
            for(int i=0;i<n;i++){await Next();await Task.Delay(200);}
        });
        async Task Prime(bool churn){
            void Request(string message){
                long t=timeline?Now():0;
                Call(host,"Command",message,(Action)(()=>{}));
                if(timeline)Phase("preview",t);
            }
            int key=(int)Get(qq,"key");
            int index=int.Parse(await Js("index"));
            string target="0020mock10"+((index+1)%4);
            string cmd="qnext34:"+key+":";
            if(churn)for(int i=0;i<5;i++){
                string other="0020mock20"+i;
                Request(cmd+other);
                await Task.Delay(112);
            }
            Request(cmd+target);
            await Until(()=>(bool)Get(qq,"primed34")&&(string)Get(qq,"warmed23")==target,5000);
        }
        await Prime(false);await Next();await Task.Delay(200);
        await Scene("qq-primed",async ()=>{
            for(int i=0;i<n;i++){await Prime(false);await Next();await Task.Delay(150);}
        });
        await Scene("qq-retarget",async ()=>{
            for(int i=0;i<n;i++){await Prime(true);await Next();await Task.Delay(150);}
        });
        await Open();await Tab("ne");
        warming=true;
        await Next("qaPlay()");await Task.Delay(450);
    }
    // Use qnext34 from the real player, including its one-second gate. Verify
    // the actual audio element and destination rather than only the UI clock.
    static async Task AutomaticQQ(int count){
        var qq=Call(host,"Service10","qq");
        await Tab("qq");
        warming=true;
        await Next("qaPlay()");
        Hide();
        var seen=new HashSet<WebView2>();
        int reused=0;
        await Scene("qq-auto",async ()=>{
            for(int i=0;i<count;++i){
                int index=int.Parse(await Js("index"));
                string target="0020mock10"+((index+1)%4);
                await Until(()=>(bool)Get(qq,"primed34")&&(string)Get(qq,"warmed23")==target,6500);
                var current=(WebView2)Get(qq,"player");
                var spare=(WebView2)Get(qq,"spare23");
                if(spare==null||current==spare||spare.IsDisposed||!spare.CoreWebView2.IsMuted)
                    throw new Exception("Preheated QQ control was not silent and separate");
                if(!seen.Add(spare))reused++;
                await Next();
                if(Get(qq,"player")!=spare||!(bool)Get(qq,"matched")||(string)Get(qq,"mid")!=target)
                    throw new Exception("Different song after preheat");
                string ok=await spare.ExecuteScriptAsync(
                    "location.pathname.endsWith('/"+target+"')&&Array.from(document.querySelectorAll('audio')).some(a=>!a.paused&&a.currentTime>0)");
                if(ok!="true")throw new Exception("Missing active audio on expected test page");
                await Until(()=>current.IsDisposed||(current.CoreWebView2.Source=="about:blank"&&current.CoreWebView2.IsMuted),750);
                if(!current.IsDisposed&&await current.ExecuteScriptAsync("document.querySelectorAll('audio,video').length")!="0")
                    throw new Exception("Old player still contains media");
            }
        });
        Console.WriteLine("PASS automatic QQ preheats {0}, {1} reused, {2} distinct standby controls, verified destinations, mute, audio and retirement",count,reused,seen.Count);
    }
    static async Task Resident(int seconds){
        long start=Now(),next=start;
        int round=0;
        Hide();
        while(Ms(Now()-start)<1000*seconds){
            if((Now()-next)>=0){
                if(round%6==0)await Open();
                if(round%6==2){await Next();Hide();}
                if(round%6==4)await Next();
                var p=Snapshot();
                residency.Add(new {seconds=Ms(Now()-start)/1000,round,shown,live,peak,opened,visible=host.Visible,
                    p.browsers,p.processes,p.renderers,p.gpus,p.hostPrivateMiB,p.webPrivateMiB,p.handles,p.webHandles,p.hostMs,p.webMs,p.gpuProcMs,p.g0,p.g1,p.g2});
                if(round%6==0){Save();Console.WriteLine("Residency t={0:F0}s, profiles={1}, processes={2}, private={3}+{4} MiB",Ms(Now()-start)/1000,p.browsers,p.processes,p.hostPrivateMiB,p.webPrivateMiB);}
                next=start+(++round)*10*Hz;
            }
            Validate();await Task.Delay(200);
        }
        if(!host.Visible)await Open();
        Save();
    }
    internal static async Task Bench(int count,int seconds,string scene,bool splash){
        AppDomain.MonitoringIsEnabled=true;
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            playerHash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes("HuntMusicPlayer.dll"))).Replace("-","").ToLowerInvariant();
        }
        string folder=Path.GetFullPath("profile");Directory.CreateDirectory(folder);
        if(scene=="assets"){
            AssetBench(folder,count);
            return;
        }
        File.WriteAllText(Path.Combine(folder,"gameAudio37.txt"),"0");
        File.WriteAllText(Path.Combine(folder,"lyricMode.txt"),"0");
        Set(asm.GetType("Paths16"),"current",folder);
        var trace=asm.GetType("Perf141");
        trace?.GetMethod("Open",All).Invoke(null,new object[]{Environment.CurrentDirectory,folder,"player"});
        var lightType=asm.GetType("Light142");
        if(light!=(lightType!=null&&(bool)lightType.GetProperty("Enabled",All).GetValue(null)))
            throw new Exception("Unexpected lightweight monitoring mode");
        var reader=new Thread(Reader){IsBackground=true};
        using(var gameWindow=new Form{ClientSize=qhd?new Size(2560,1440):new Size(1920,1080),ShowInTaskbar=false})
        using(panel=(Form)Activator.CreateInstance(asm.GetType("PanelMusic")))
        using(host=(Form)Activator.CreateInstance(music,new object[]{(Action)(()=>{})}))
        using(var ipc=(IDisposable)Activator.CreateInstance(asm.GetType("ScreenBus"),true))
        using(var tick=new Timer{Interval=110}){
            game=gameWindow.Handle;_=panel.Handle;
            ((Timer)GetPanel("timer")).Stop();
            Set(panel,"site",host);Set(panel,"game",game);
            Set(host,"starting",true);Set(host,"qq",false);Set(host,"bili",false);
            Set(Get(host,"Lyrics"),"style",0);
            host.SetBounds(-25000,-25000,qhd?1920:1616,qhd?1080:909);host.Opacity=0;
            map=(MemoryMappedViewAccessor)ipc.GetType().GetField("mem",All).GetValue(ipc);
            host.ControlAdded+=(o,e)=>{if(e.Control is WebView2 v)Observe(v);};
            foreach(string key in new[]{"ne","bi","qq"}){
                var service=Call(host,"Service10",key);
                ((Control)Get(service,"audioHost34")).ControlAdded+=(o,e)=>Observe((WebView2)e.Control);
            }
            try{
                reader.Start();await Until(()=>map.ReadInt64(0)>0);
                started=Now();
                Set(panel,"wanted",true);
                if(splash)Call(host,"Prepare27",true);
                host.Show();
                if(splash)Call(host,"Start27");
                Call(host,"Paint22",game,true);CallPanel("Drive27");
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"WebView"),
                    new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
                ui=new WebView2{Dock=DockStyle.Fill};host.Controls.Add(ui);ui.BringToFront();_=ui.Handle;
                await ui.EnsureCoreWebView2Async(env);Set(host,"ui",ui);
                var core=ui.CoreWebView2;
                core.WebMessageReceived+=(o,e)=>{try{Message(e.TryGetWebMessageAsString());}catch(Exception ex){failed=ex;}};
                await core.AddScriptToExecuteOnDocumentCreatedAsync("window.errors10=[];addEventListener('error',e=>errors10.push(e.message))");
                ui.NavigateToString(((string)Call(host,"Interface")).Replace("INIT_ALPHA","82").Replace("LYRICMODE11","0"));
                await WaitFor("window.liveTest&&typeof library10==='function'");
                Set(host,"html27",true);
                await (Task)Call(host,"PrepareLibrary10",env);
                tick.Tick+=(o,e)=>{try{Call(host,"Tick10");}catch(Exception ex){failed=ex;}};
                tick.Start();
                await WaitFor("!document.body.classList.contains('locked')&&$('nick').textContent==='ne'");
                await Js(Setup);
                await Until(()=>Interlocked.Read(ref firstAck)>0&&(bool)Get(host,"backed"),12000);
                Console.WriteLine("Cold menu ready {0:F1} ms. {1} × {2}, browser {3}",Ms(firstAck-started),host.Width,host.Height,env.BrowserVersionString);
                if(qhd&&(host.Width!=1920||host.Height!=1080))throw new Exception("Unexpected QHD panel dimensions");
                results.Add(new {name="cold",ms=Ms(firstAck-started),splash});
                if(scene=="all"||scene=="menu"||scene=="opening")await Menu(count,scene=="opening");
                if(scene=="all"||scene=="audio")await Clips(count);
                if(scene=="all"||scene=="qq")await QQ(count);
                if(scene=="qq-auto")await AutomaticQQ(count);
                if(scene=="guards")await Guards(count);
                if(scene=="idle"||seconds>0){
                    await Multi();await Next("qaPlay()");await Task.Delay(500);
                    await Resident(seconds>0?seconds:30);
                }
                Save();Validate();
                if(probeStall){
                    // Only in this local test process and after measured scenes.
                    // The real panel timer is stopped by the fixture.
                    var pulse=lightType.GetMethod("Pulse",All);
                    var args=new object[]{true};
                    pulse.Invoke(null,args);
                    Thread.Sleep(155);
                    pulse.Invoke(null,args);
                    string dir=Path.Combine(folder,"HuntMusic","MHW","stutters");
                    await Until(()=>Directory.Exists(dir)&&Directory.GetFiles(dir,"*.log").Length==1,4000);
                    var file=Directory.GetFiles(dir,"*.log")[0];
                    string report="";
                    await Until(()=>{
                        try{
                            report=File.ReadAllText(file);
                            int peak=report.LastIndexOf(",player,ui_gap,",StringComparison.Ordinal);
                            return peak>=0&&report.LastIndexOf(",monitor,tail,",StringComparison.Ordinal)>peak;
                        }
                        catch(IOException){return false;}
                    },12500);
                    foreach(string tag in new[]{",monitor,incident,",",player,ui_gap,",",monitor,game,",",monitor,web,"})
                        if(!report.Contains(tag))throw new Exception("No "+tag+" in automatic log");
                    Console.WriteLine("PASS isolated 155 ms UI stall and single automatic log with process samples");
                }
                Console.WriteLine("PASS real WebView2, {0} silent media loads, {1} commands, {2} menu acks, peak {3} active views",loads,commands,shown,peak);
            }finally{
                done=true;if(reader.IsAlive)reader.Join(2000);
                tick.Stop();CallPanel("Finish33");
                bool tracing=trace!=null&&!light&&(bool)trace.GetProperty("Enabled",All).GetValue(null);
                trace?.GetMethod("Stop",All).Invoke(null,null);
                if(tracing){
                    // Only this stand-alone benchmark waits for the final CSV
                    // batch. Game shutdown never waits on diagnostic I/O.
                    var perfDir=Path.Combine(folder,"HuntMusic","MHW","performance");
                    for(int i=0;i<100;i++){
                        var files=Directory.Exists(perfDir)?Directory.GetFiles(perfDir,"player0.csv",SearchOption.AllDirectories):Array.Empty<string>();
                        if(files.Length==1){
                            try{
                                using(var f=File.Open(files[0],FileMode.Open,FileAccess.Read,FileShare.None))
                                    if(f.Length>0)break;
                            }catch(IOException){}
                        }
                        Thread.Sleep(20);
                    }
                }
            }
        }
    }
}
