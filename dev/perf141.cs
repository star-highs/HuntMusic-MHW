// Included in both the Framework Player and the .NET World plug-in. Stopwatch
// is the shared QPC timebase. Only fixed tags and numeric observations enter
// the tape. The callbacks never format a row, wait for space or touch a file.
internal sealed partial class Perf141 {
    struct Row {
        internal long at,elapsed,value;
        internal int number;
        internal string tag;
    }
    const int Capacity=8192;
    const long Limit=24L*1024*1024;
    Row[] incoming=new Row[Capacity],batch=new Row[Capacity];
    readonly object gate=new object();
    readonly ManualResetEvent close=new ManualResetEvent(false);
    readonly string directory,channel;
    int size,dropped;
    volatile int[] roots=Array.Empty<int>();
    static volatile Perf141 target;
    static long nextCPU;
    internal static bool Detailed=>target!=null;
    internal static bool Enabled=>Detailed||Light142.Enabled;
    internal static long Start=>Enabled?Stopwatch.GetTimestamp():0;
    internal static bool Mode(string s)=>s=="perf"||s=="perf-no-screen"||s=="perf-no-hud"||s=="perf-no-lyrics"||s=="perf-no-sample";
    internal static void Begin(string side){
        try{
            using(var proc=Process.GetCurrentProcess()){
                Open(Path.GetDirectoryName(proc.MainModule.FileName),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),side);
            }
        }catch{}
    }
    internal static void Open(string game,string local,string side){
        try{
            if(Enabled||string.IsNullOrEmpty(local)||(side!="player"&&side!="world"))return;
            var f=new FileInfo(Path.Combine(game,"nativePC","HuntMusicMod","quest-diagnostics.txt"));
            if(!f.Exists||f.Length>80)return;
            string mode=File.ReadAllText(f.FullName).Trim();
            if(mode=="trace"||mode=="light"){
                Light142.Open(local,side=="world");
                return;
            }
            if(!Mode(mode))return;
            using(var proc=Process.GetCurrentProcess()){
                var path=Path.Combine(local,"HuntMusic","MHW","performance",proc.Id+"-"+proc.StartTime.ToUniversalTime().Ticks);
                var w=new Perf141(path,side);
                target=w;
                new Thread(w.Run){IsBackground=true,Name="HuntMusic performance "+side}.Start();
            }
        }catch{target=null;}
    }
    Perf141(string path,string side){directory=path;channel=side;}
    internal static void Stop(){
        Light142.Stop();
        var t=target;target=null;
        try{t?.close.Set();}catch(ObjectDisposedException){}
    }
    internal static void WebViews(int[] owners){var t=target;if(t!=null)t.roots=owners;else Light142.Owners(owners);}
    internal static void Mark(string name,long start=0,int number=0,long value=0){
        var t=target;
        if(t==null){Light142.Mark(name,start,number,value);return;}
        long now=Stopwatch.GetTimestamp();
        if(!Monitor.TryEnter(t.gate)){Interlocked.Increment(ref t.dropped);return;}
        try{
            if(t.size<t.incoming.Length)t.incoming[t.size++]=new Row{
                at=now,tag=name,elapsed=start>0?now-start:0,number=number,value=value
            };
            else Interlocked.Increment(ref t.dropped);
        }finally{Monitor.Exit(t.gate);}
    }
    [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")]static extern bool GetThreadTimes(IntPtr thread,out long made,out long end,out long kernel,out long user);
    internal static void ThreadTime(){
        if(target==null)return;
        long now=Stopwatch.GetTimestamp();
        if(now<nextCPU)return;
        nextCPU=now+Stopwatch.Frequency;
        if(GetThreadTimes(GetCurrentThread(),out _,out _,out var k,out var u))
            Mark("thread_us",0,Environment.CurrentManagedThreadId,(k+u)/10);
    }
    static void Write(StreamWriter output,long time,string tag,long elapsed,int n,long value){
        output.Write(time);output.Write(',');output.Write(tag);output.Write(',');
        output.Write(elapsed);output.Write(',');output.Write(n);output.Write(',');
        output.WriteLine(value);
    }
    // Only sample PIDs reported by our own WebView2 environments. No process
    // enumeration, page URLs, titles, file names, account or media identifiers.
    // Implemented only by the Framework Player. No extra dependencies or
    // counter queries on the World render and update paths.
    partial void WriteGpu141(StreamWriter output,long time,int game,int[] web);
    partial void WritePlatform141(StreamWriter output,long time,Process self);
    partial void CloseGpu141();
    void Resources(StreamWriter output,Process self){
        self.Refresh();
        long t=Stopwatch.GetTimestamp();
        Write(output,t,"gc",0,0,GC.CollectionCount(0));
        Write(output,t,"gc",0,1,GC.CollectionCount(1));
        Write(output,t,"gc",0,2,GC.CollectionCount(2));
        if(channel!="player")return;
        Write(output,t,"game",0,self.HandleCount,self.PrivateMemorySize64);
        Write(output,t,"game_cpu_us",0,0,self.TotalProcessorTime.Ticks/10);
        WritePlatform141(output,t,self);
        long mem=0,cpu=0,gpu=0;
        int count=0,handles=0;
        var gpuOwners=new System.Collections.Generic.List<int>();
        foreach(var token in roots){
            try{
                using(var p=Process.GetProcessById(Math.Abs(token))){
                    if(!string.Equals(p.ProcessName,"msedgewebview2",StringComparison.OrdinalIgnoreCase))continue;
                    long us=p.TotalProcessorTime.Ticks/10;
                    if(token<0){gpu+=us;gpuOwners.Add(p.Id);}
                    cpu+=us;mem+=p.PrivateMemorySize64;handles+=p.HandleCount;count++;
                }
            }catch{} // A spare browser may have exited since the UI snapshot.
        }
        Write(output,t,"web",0,count,mem);
        Write(output,t,"web_cpu_us",0,handles,cpu);
        Write(output,t,"web_gpu_cpu_us",0,0,gpu);
        WriteGpu141(output,t,self.Id,gpuOwners.ToArray());
    }
    void Run(){
        try{
            Directory.CreateDirectory(directory);
            // Bound each session to two alternating files per runtime.
            // CreateNew protects unrelated files. Reuse our own handles
            // across rotations without reopening a potentially replaced path.
            using(var self=Process.GetCurrentProcess())
            using(var first=Create(0))
            using(var second=Create(1)){
                int part=0;
                while(true){
                    var file=(part++&1)==0?first:second;
                    file.SetLength(0);file.Position=0;
                    using(var output=new StreamWriter(file,new UTF8Encoding(false),65536,true)){
                        output.WriteLine("ticks,event,duration,number,value");
                        Write(output,Stopwatch.GetTimestamp(),"frequency",0,part,Stopwatch.Frequency);
                        while(file.Position<Limit){
                            bool last=close.WaitOne(2000);
                            int n;
                            lock(gate){
                                var spare=batch;batch=incoming;incoming=spare;
                                n=size;size=0;
                            }
                            for(int i=0;i<n;i++){
                                var r=batch[i];
                                Write(output,r.at,r.tag,r.elapsed,r.number,r.value);
                            }
                            int loss=Interlocked.Exchange(ref dropped,0);
                            if(loss!=0)Write(output,Stopwatch.GetTimestamp(),"dropped",0,loss,0);
                            try{Resources(output,self);}catch{}
                            output.Flush();
                            if(last)return;
                        }
                    }
                }
            }
        }catch{} // Optional diagnosis must not affect startup, audio or rendering.
        finally{
            if(target==this)target=null;
            CloseGpu141();
            close.Dispose();
        }
    }
    FileStream Create(int i)=>new FileStream(Path.Combine(directory,channel+i+".csv"),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
}
