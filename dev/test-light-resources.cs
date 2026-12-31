// Independent tests for the in-memory sampler. No game or player is loaded.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
#if WITH_WEBVIEW
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
#endif

static class LightResourceTest
{
    [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern bool GetProcessHandleCount(IntPtr process,out int count);

    static void Check(bool ok,string name)
    {
        if(!ok)throw new Exception(name);
    }

    struct Row { internal int number; internal long value; }
    static readonly HashSet<string> allowed=new HashSet<string>{
        "system_cpu","system_memory","game","web","web_handles","game_cpu","web_cpu","web_gpu_cpu",
        "game_read","game_write","web_read","web_write"
    };
    static readonly Dictionary<string,Row> rows=new Dictionary<string,Row>();
    static bool invalid;
    static void Record(string key,int number,long value)
    {
        invalid|=!allowed.Contains(key)||rows.ContainsKey(key);
        rows[key]=new Row{number=number,value=value};
    }
    static void Read(LightResources142 sampler,int[] roots)
    {
        rows.Clear();
        sampler.Sample(roots,Record);
        Check(!invalid,"unexpected or duplicate label");
        Check(rows["game"].number>0&&rows["game"].value>0,"game handles and private bytes");
        Check(rows["system_memory"].number>=0&&rows["system_memory"].number<=100&&
              rows["system_memory"].value>0,"physical memory");
        if(rows.TryGetValue("system_cpu",out var r))
            Check(r.number>0&&r.value>=0&&r.value<=100000,"machine CPU range");
    }

    static int busy;
    static void Work(string file)
    {
        byte[] b=new byte[65536];
        File.WriteAllBytes(file,b);
        Check(File.ReadAllBytes(file).Length==b.Length,"I/O fixture");
        long until=Stopwatch.GetTimestamp()+Stopwatch.Frequency/16;
        while(Stopwatch.GetTimestamp()<until)busy=unchecked(busy*17+5);
    }
    sealed class Child : IDisposable
    {
        readonly Process process;
        internal readonly int Id;
        internal Child()
        {
            var info=new ProcessStartInfo(Path.GetFullPath("ResourceChild142.exe"),"--child"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true
            };
            process=Process.Start(info);
            Id=process.Id;
            Check(process.StandardOutput.ReadLine()=="ready","worker setup");
        }
        internal void Work()
        {
            process.StandardInput.WriteLine("work");
            Check(process.StandardOutput.ReadLine()=="done","worker activity");
        }
        public void Dispose()
        {
            process.StandardInput.Close();
            Check(process.WaitForExit(5000)&&process.ExitCode==0,"worker shutdown");
            process.Dispose();
        }
    }

    static long sink;
    static void Consume(string key,int number,long value){sink+=number+value+key.Length;}
    static void Measure(LightResources142 sampler,int[] roots,string title,int count,bool paced)
    {
        var timer=typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread",BindingFlags.Static|BindingFlags.Public);
        Func<long> allocated=timer!=null?(Func<long>)Delegate.CreateDelegate(typeof(Func<long>),timer):null;
        var costs=new long[count];
        // Three samples per immutable PID snapshot, matching the 5s/15s schedule.
        var alternate=(int[])roots.Clone();
        var current=roots;
        Action<string,int,long> callback=Consume;
        for(int i=0;i<32;i++)sampler.Sample(roots,callback);
        Check(GetProcessHandleCount(GetCurrentProcess(),out var h0),"handle counter");
        long bytes=allocated==null?-1:0;
        if(allocated!=null)allocated();
        for(int i=0;i<count;i++)
        {
            if(paced)Thread.Sleep(1); // Measure full interval paths separately from the tight loop.
            if(i%3==2)current=current==roots?alternate:roots;
            long start=allocated==null?0:allocated();
            long then=Stopwatch.GetTimestamp();
            sampler.Sample(current,callback);
            costs[i]=Stopwatch.GetTimestamp()-then;
            if(allocated!=null)bytes+=allocated()-start;
        }
        Check(GetProcessHandleCount(GetCurrentProcess(),out var h1)&&h1<=h0+3,"handle leak");
        Array.Sort(costs);
        double us=1e6/Stopwatch.Frequency;
        double q(double p)=>costs[(int)Math.Ceiling(p*count)-1]*us;
        long sum=0;
        foreach(long x in costs)sum+=x;
        Console.WriteLine(FormattableString.Invariant(
            $"{title} paced={paced} n={count} mean_us={sum*us/count:F2} p50_us={q(.50):F2} p95_us={q(.95):F2} p99_us={q(.99):F2} max_us={q(1):F2} allocated_total={bytes} handle_delta={h1-h0}"));
    }

    // The same PID returning with another creation time must not inherit deltas.
    static void CheckReuse()
    {
        const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(LightResources142);
        var p=type.GetNestedType("Point",BindingFlags.NonPublic);
        var g=type.GetNestedType("Group",BindingFlags.NonPublic);
        var old=Activator.CreateInstance(p);
        var current=Activator.CreateInstance(p);
        p.GetField("created",fields).SetValue(old,1L);
        p.GetField("created",fields).SetValue(current,2L);
        p.GetField("cpu",fields).SetValue(current,5000L);
        var group=Activator.CreateInstance(g);
        var add=g.GetMethod("Add",fields);
        add.Invoke(group,new[]{current,old,true});
        Check((int)g.GetField("count",fields).GetValue(group)==1&&(int)g.GetField("pairs",fields).GetValue(group)==0,
              "PID reuse");
        p.GetField("created",fields).SetValue(old,2L);
        add.Invoke(group,new[]{current,old,true});
        Check((long)g.GetField("gpuCpu",fields).GetValue(group)==5000L&&
              (bool)g.GetField("incompleteIo",fields).GetValue(group),"valid pair with missing I/O");
        var convert=type.GetMethod("Cores",BindingFlags.Static|BindingFlags.NonPublic);
        Check((long)convert.Invoke(null,new object[]{12500000L,5*Stopwatch.Frequency})==250,"CPU unit");
    }

    static void Stock()
    {
        using(var sampler=new LightResources142())
        using(var child=new Child())
        {
            Read(sampler,null);
            Check(rows.Count==4&&rows["web"].value==0&&rows["web_handles"].value==0,"baseline");
            Thread.Sleep(50);
            Read(sampler,new[]{0,int.MinValue,GetCurrentProcessId(),child.Id,-child.Id});
            Check(rows["web_handles"].number==1&&rows["web"].number==0&&rows["web"].value==-1&&
                  rows["web_handles"].value==-1&&!rows.ContainsKey("web_cpu"),"unrelated child rejected");
            Check(rows.ContainsKey("system_cpu"),"system time delta");
            Measure(sampler,Array.Empty<int>(),"host",1000,false);
            Measure(sampler,Array.Empty<int>(),"host",128,true);
            sampler.Sample(null,(key,n,v)=>{throw new Exception("recorder failure");});
            Read(sampler,null);
            Check(rows.Count==4,"callback failure breaks interval");
            sampler.Dispose();
            rows.Clear();
            sampler.Sample(null,Record);
            Check(rows.Count==0,"no data after dispose");
        }
        CheckReuse();
        Console.WriteLine("stock PASS filter, units, reuse, callback, dispose");
    }

    // Only this test variant substitutes our own child basename for the WebView2 basename.
    static void Fixture()
    {
        using(var sampler=new LightResources142())
        using(var b=new Child())
        {
            int[] ids;
            using(var a=new Child())
            {
                var one=new[]{a.Id,-a.Id,-a.Id};
                Read(sampler,one);
                Check(rows.Count==4&&rows["web"].number==1&&rows["web_handles"].number==1,"dedup and first sample");
                Check(rows["web"].value>0&&rows["web_handles"].value>0,"live child memory and handles");
                // Simulate the PID changing hands between two uses of the same snapshot.
                const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
                var prior=(System.Collections.IDictionary)typeof(LightResources142).GetField("previous",fields).GetValue(sampler);
                var entry=prior[a.Id];
                entry.GetType().GetField("created",fields).SetValue(entry,1L);
                prior[a.Id]=entry;
                Read(sampler,one);
                Check(rows["web"].number==0&&rows["web"].value==-1,"stale identity rejected");
                Read(sampler,one);
                Check(rows["web"].number==0,"stale identity not re-admitted");
                Read(sampler,(int[])one.Clone());
                Check(rows["web"].number==1&&!rows.ContainsKey("web_cpu"),"fresh snapshot resets identity");
                a.Work();
                Work("host.bin");
                ids=new[]{b.Id,a.Id,-a.Id};
                Read(sampler,ids);
                Check(rows.Count==12&&rows["web"].number==2&&rows["web_cpu"].number==1,"new child baseline");
                Check(rows["game_cpu"].value>0&&rows["web_cpu"].value>0&&
                      rows["web_gpu_cpu"].value==rows["web_cpu"].value,"CPU attribution");
                foreach(string key in new[]{"game_read","game_write","web_read","web_write"})
                    Check(rows[key].number>=1&&rows[key].value>=65536,"I/O "+key);
                Thread.Sleep(30);
                Read(sampler,new[]{-a.Id,b.Id});
                Check(rows["web_cpu"].number==2&&rows["web_gpu_cpu"].number==1,"snapshot order");
                Measure(sampler,ids,"two_children",1000,false);
                Measure(sampler,ids,"two_children",128,true);
            }
            Thread.Sleep(15);
            Read(sampler,ids);
            Check(rows["web_handles"].number==2&&rows["web"].number==1&&rows["web_cpu"].number==1&&
                  !rows.ContainsKey("web_gpu_cpu"),"departed worker");
            Thread.Sleep(15);
            Read(sampler,null);
            Check(rows["web"].value==0&&rows["web_cpu"].value==0&&rows["web_read"].value==0,"empty subtree");
            Thread.Sleep(15);
            Read(sampler,new[]{b.Id});
            Check(rows["web"].number==1&&!rows.ContainsKey("web_cpu")&&!rows.ContainsKey("web_write"),"reconnect");
        }
        Console.WriteLine("fixture PASS CPU, I/O, memory, handles, dedup, arrival, exit, reconnect");
    }

#if WITH_WEBVIEW
    static async Task WebTest(Form form)
    {
        CoreWebView2Environment.SetLoaderDllFolderPath(Environment.CurrentDirectory);
        var options=new CoreWebView2EnvironmentOptions{
            AdditionalBrowserArguments="--disable-background-networking --disable-sync --disable-component-update --host-resolver-rules=\"MAP * ~NOTFOUND\""
        };
        string profile=Path.GetFullPath("blank-profile");
        var env=await CoreWebView2Environment.CreateAsync(null,profile,options);
        using(var view=new WebView2())
        {
            form.Controls.Add(view);
            await view.EnsureCoreWebView2Async(env);
            var core=view.CoreWebView2;
            Check(Path.GetFullPath(env.UserDataFolder)==profile,"isolated profile");
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(s,e)=>{
                if(e.Request.Uri.StartsWith("http",StringComparison.OrdinalIgnoreCase))
                    e.Response=env.CreateWebResourceResponse(Stream.Null,403,"Offline","");
            };
            core.NavigationStarting+=(s,e)=>{
                if(!e.Uri.StartsWith("about:blank",StringComparison.OrdinalIgnoreCase))e.Cancel=true;
            };
            var loaded=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            core.NavigationCompleted+=(s,e)=>loaded.TrySetResult(e.IsSuccess);
            core.Navigate("about:blank");
            Check(await Task.WhenAny(loaded.Task,Task.Delay(8000))==loaded.Task&&loaded.Task.Result,"blank page");
            await Task.Delay(400);
            int[] Snapshot()
            {
                var entries=new HashSet<int>();
                foreach(var item in env.GetProcessInfos())
                    if(item.ProcessId>0)entries.Add(item.Kind==CoreWebView2ProcessKind.Gpu?-item.ProcessId:item.ProcessId);
                var result=new int[entries.Count];
                entries.CopyTo(result);
                return result;
            }
            var roots=Snapshot();
            using(var sampler=new LightResources142())
            {
                await Task.Run(()=>Read(sampler,roots));
                await Task.Delay(5000);
                var next=Snapshot();
                await Task.Run(()=>{
                    Read(sampler,next);
                    Check(rows["web"].number>0&&rows["web_cpu"].number>0&&rows["web"].value>0&&
                          rows["web_handles"].value>0&&rows.ContainsKey("web_read")&&rows.ContainsKey("web_write"),
                          "real child counters");
                    Console.WriteLine(FormattableString.Invariant(
                        $"blank interval_ms={rows["game_cpu"].number} candidates={rows["web_handles"].number} live={rows["web"].number} pairs={rows["web_cpu"].number} gpu_pairs={(rows.ContainsKey("web_gpu_cpu")?rows["web_gpu_cpu"].number:-1)} private_bytes={rows["web"].value} handles={rows["web_handles"].value}"));
                    Measure(sampler,next,"blank",1000,false);
                    Measure(sampler,next,"blank",128,true);
                });
            }
        }
        Console.WriteLine("blank PASS");
    }
    static void RunWeb()
    {
        using(var form=new Form{ShowInTaskbar=false,Opacity=0})
        {
            Exception failure=null;
            form.Shown+=async (s,e)=>{
                try{await WebTest(form);}
                catch(Exception ex){failure=ex;}
                finally{form.Close();}
            };
            Application.Run(form);
            if(failure!=null)throw failure;
        }
    }
#endif

    [STAThread] static int Main(string[] args)
    {
        try
        {
            switch(args[0])
            {
                case "--child":
                    Console.WriteLine("ready");
                    while(Console.ReadLine()=="work"){Work("worker.bin");Console.WriteLine("done");}
                    break;
                case "--stock":Stock();break;
                case "--fixture":Fixture();break;
#if WITH_WEBVIEW
                case "--blank":RunWeb();break;
#endif
                default:return 2;
            }
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
