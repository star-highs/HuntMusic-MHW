using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal sealed partial class Light142 {
    const int Pending=2048, History=2048;
    const byte Player=1, World=2, MonitorSide=3;
    struct Item {
        internal long at,elapsed,value;
        internal string tag;
        internal int n;
        internal byte side;
        internal Item(long time,byte source,string name,long duration=0,int count=0,long data=0){
            at=time;side=source;tag=name;elapsed=duration;n=count;value=data;
        }
    }
    sealed class ByTime:IComparer<Item> {
        internal static readonly ByTime Instance=new ByTime();
        public int Compare(Item a,Item b)=>a.at.CompareTo(b.at);
    }

    ManualResetEvent finish;
    Item[] pending,spare,history;
    int count;
    long kept,reported;
    long cursor;
    readonly List<Item> fresh=new List<Item>(512);
    long sampled;
    bool foreground=true,saveActive,firstCapture=true;
    long lastFrame,previousSlow,initialSave,endSave;
    int epoch,frames,slow;
    long smoothGap,worstGap;
    Item problem,original,webProbe;
    int reason,originalReason;
    string logName;
    FileInfo142 identity;
    long logLength;
    long nextWrite;
    int incidents;
    int width,height,branch;
    int selected;
    struct Peak {
        internal Item item;
        internal int count;
        internal long total;
        internal void Add(Item row,long delta=0){
            if(++count==1 || row.elapsed>item.elapsed)item=row;
            total+=delta;
        }
    }
    Peak updates,rendering,textures,previews,comparisons,uploads,acks;
    int live,empty,full;

    partial void StartLogger(){
        pending=new Item[Pending];spare=new Item[Pending];history=new Item[History];
        finish=new ManualResetEvent(false);
        var thread=new Thread(RunLight){IsBackground=true,Name="HuntMusic stutter monitor"};
        try{thread.Priority=ThreadPriority.BelowNormal;}catch{}
        try{thread.Start();}catch{finish.Dispose();throw;}
    }
    partial void StopLogger(){
        // On shutdown, do not join a worker from a game or UI callback.
        try{finish?.Set();}catch(ObjectDisposedException){}
    }
    static bool Accept(string name){
        switch(name){
            case "focus":case "ui_gap":case "menu_key":case "media_key":
            case "menu":case "close":case "request":case "display":case "branch":
            case "switch":case "clock":case "bind":case "size":case "warm_bind":
            case "qq_play":case "warm_create":case "player_create":case "warm_request":
            case "warm_navigate":case "warm_ready":case "warm_dispose":case "relay_signal":
            case "capture":case "compare":case "publish":case "ack":case "splash":
            case "web_probe":case "cover_prepare":case "glyph_prepare":
            case "relay_full":case "relay_empty":return true;
            default:return false;
        }
    }
    partial void PlayerMark(string name,long at,long elapsed,int n,long value){
        if(!Accept(name))return;
        if(!Monitor.TryEnter(gate)){Interlocked.Increment(ref missed);return;}
        try{
            if(stopped||pending==null)return;
            if(count==pending.Length){Interlocked.Increment(ref missed);return;}
            pending[count++]=new Item(at,Player,name,elapsed,n,value);
        }finally{Monitor.Exit(gate);}
    }
    void ReadPlayer(){
        int n;
        lock(gate){
            var a=pending;pending=spare;spare=a;
            n=count;count=0;
        }
        for(int i=0;i<n;i++)fresh.Add(spare[i]);
        int lost=Interlocked.Exchange(ref missed,0);
        if(lost!=0)fresh.Add(new Item(Stopwatch.GetTimestamp(),Player,"lost",0,lost));
    }
    void ReadWorld(){
        if(shared==null)return;
        long high=shared.ReadInt64(0L);
        if(high<=cursor||high>=MaxSerial)return;
        long now=Stopwatch.GetTimestamp();
        if(high-cursor>Slots){
            fresh.Add(new Item(now,World,"lost",0,(int)Math.Min(int.MaxValue,high-cursor-Slots)));
            cursor=high-Slots;
            ResetFrames();
        }
        // If the world producer wraps while we read, skip the overwritten
        // slot. The version on both sides of every row must match.
        while(cursor<high){
            long id=++cursor,pos=Slot(id);
            if(shared.ReadInt64(pos)!=id)continue;
            Thread.MemoryBarrier();
            long at=shared.ReadInt64(pos+8), elapsed=shared.ReadInt64(pos+16);
            int code=shared.ReadInt32(pos+24),n=shared.ReadInt32(pos+28);
            long value=shared.ReadInt64(pos+32);
            Thread.MemoryBarrier();
            if(shared.ReadInt64(pos)!=id||code<=0||code>=tags.Length||
               at<zero-10*Hz||at>now||elapsed<0||elapsed>3600*Hz)continue;
            fresh.Add(new Item(at,World,tags[code],elapsed,n,value));
        }
    }
    static long Us(long delta)=>(long)(delta*(1000000.0/Hz));
    void Keep(Item row){history[(int)(kept++&(History-1))]=row;}
    void Resource(string name,int n,long value){Keep(new Item(sampled,MonitorSide,name,0,n,value));}
    void ResetFrames(){lastFrame=previousSlow=smoothGap=0;}
    void Alarm(Item row,int why){
        if(!foreground)return;
        if(problem.at==0||row.elapsed>problem.elapsed){problem=row;reason=why;}
    }
    void Frame(Item row){
        if(row.n!=epoch){epoch=row.n;ResetFrames();}
        if(!foreground)return;
        long begin=row.at-row.elapsed,dt=begin-lastFrame;
        bool adjacent=lastFrame!=0&&dt>0&&dt<Hz*5;
        lastFrame=begin;
        rendering.Add(row);
        if(row.elapsed*30>=Hz)Alarm(row,2);
        if(!adjacent){smoothGap=previousSlow=0;return;}
        ++frames;
        if(dt>worstGap)worstGap=dt;
        if(dt*30>Hz)++slow;
        // A 30 fps cap should not fill the log. In addition to isolated
        // >=50 ms gaps, catch a cluster of >33 ms gaps after a smooth run.
        bool absolute=dt>=Hz/20;
        bool changed=smoothGap>0&&smoothGap<Hz/38&&dt*30>Hz&&dt>smoothGap*3/2;
        if(absolute||changed){
            var gap=new Item(begin,World,"gap",dt,row.n,Us(row.elapsed));
            Keep(gap);
            if(absolute||(previousSlow!=0&&begin-previousSlow<Hz))Alarm(gap,1);
            previousSlow=begin;
        }
        long limited=Math.Min(Hz/15,dt);
        smoothGap=smoothGap==0?limited:(smoothGap*15+limited)/16;
    }
    void Observe(Item r){
        switch(r.tag){
            case "focus":
                foreground=r.n==1;
                ResetFrames();
                break;
            case "epoch":case "device":case "world_start":case "world_end":
                ResetFrames();break;
            case "render":Frame(r);return;
            case "sample":updates.Add(r);if(r.elapsed*30>=Hz)Alarm(r,3);return;
            case "texture_load":
                textures.Add(r);
                live=Math.Max(live,(int)Math.Min(int.MaxValue,Math.Max(0,r.value)));
                if(r.elapsed>=Hz/40)Alarm(r,4);
                return;
            case "glyph_load":case "cover_load":
                if(r.elapsed>=Hz/40)Alarm(r,4);
                break;
            case "capture":
                previews.Add(r);
                // Startup can span several slow asynchronous previews. Real
                // render or UI stalls are still measured during this time.
                if(!firstCapture&&r.at-zero>=5*Hz&&r.elapsed>=Hz*15/100)Alarm(r,6);
                firstCapture=false;
                return;
            case "compare":comparisons.Add(r);if(r.elapsed>=Hz/40)Alarm(r,7);return;
            case "publish":uploads.Add(r,Math.Max(0,r.value));if(r.elapsed>=Hz/40)Alarm(r,7);return;
            case "ack":acks.Add(r);return;
            case "relay_empty":++empty;return;
            case "relay_full":++full;return;
            case "branch":branch=r.n;break;
            case "web_probe":webProbe=r;break;
            case "size":width=r.n;height=(int)r.value;break;
            case "switch":selected=(int)r.value;break;
            case "ui_gap":if(r.elapsed>=Hz/10)Alarm(r,5);break;
            case "bind":case "warm_bind":if(r.elapsed>=Hz/20)Alarm(r,8);break;
        }
        Keep(r);
    }
    void SavePeak(ref Peak p){
        if(p.count==0)return;
        Keep(p.item);p=default;
    }
    void FinishBatch(long t){
        if(frames>0)Keep(new Item(t,World,"frames",worstGap,frames,slow));
        if(textures.count!=0)Keep(new Item(t,World,"textures",textures.item.elapsed,textures.count,live));
        if(uploads.count!=0)Keep(new Item(t,Player,"jpeg",uploads.item.elapsed,uploads.count,uploads.total));
        if(previews.count!=0)Keep(new Item(t,Player,"captures",previews.item.elapsed,previews.count,comparisons.count));
        if(empty!=0||full!=0)Keep(new Item(t,Player,"relay",0,empty,full));
        SavePeak(ref updates);SavePeak(ref rendering);SavePeak(ref textures);
        SavePeak(ref previews);SavePeak(ref comparisons);SavePeak(ref uploads);SavePeak(ref acks);
        frames=slow=live=empty=full=0;worstGap=0;
    }

    const string FileMagic="# HuntMusic-MHW stutter 1";
    const long FileBudget=2*1024*1024;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static bool Regular(string file){
        return (File.GetAttributes(file)&FileAttributes.ReparsePoint)==0;
    }
    // Only retire our own unmodified name family, in this private folder.
    // Leave user-named files, links and unrecognized contents untouched.
    void Prune(){
        try{
            if(!Regular(folder)||!Regular(Path.GetDirectoryName(folder))||
                !Regular(Path.GetDirectoryName(Path.GetDirectoryName(folder))))return;
            var paths=Directory.GetFiles(folder,"HM-stutter-*.log");
            if(paths.Length<=8)return;
            Array.Sort(paths,StringComparer.Ordinal);
            int found=0;
            for(int i=paths.Length-1;i>=0;i--){
                try{
                    string path=paths[i],name=Path.GetFileName(path);
                    if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^HM-stutter-[0-9]{8}-[0-9]{6}-[0-9a-f]{8}\.log$")||
                       !Regular(path))continue;
                    if(path==logName){found++;continue;}
                    byte[] header=new byte[FileMagic.Length];
                    using(var old=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        if(old.Read(header,0,header.Length)!=header.Length||Encoding.ASCII.GetString(header)!=FileMagic)continue;
                    }
                    if(++found>8)File.Delete(path);
                }catch{}
            }
        }catch{}
    }
    [StructLayout(LayoutKind.Sequential,Pack=4)]
    struct FileInfo142 {
        internal uint flags,createdLow,createdHigh,accessLow,accessHigh,writeLow,writeHigh;
        internal uint volume,sizeHigh,sizeLow,links,indexHigh,indexLow;
        internal bool Same(FileInfo142 other)=>volume==other.volume&&indexHigh==other.indexHigh&&
            indexLow==other.indexLow&&createdLow==other.createdLow&&createdHigh==other.createdHigh;
    }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll",ExactSpelling=true)]
    static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle file,out FileInfo142 data);
    FileStream OpenLog(){
        Directory.CreateDirectory(folder);
        if(logName!=null&&File.Exists(logName)&&Regular(logName)){
            var reopen=new FileStream(logName,FileMode.Open,FileAccess.Write,FileShare.Read,16384);
            try{
                if(GetFileInformationByHandle(reopen.SafeFileHandle,out var info)&&info.links==1&&
                   identity.Same(info)&&reopen.Length==logLength){
                    reopen.Position=logLength;
                    return reopen;
                }
            }catch{reopen.Dispose();throw;}
            reopen.Dispose();
        }
        string name="HM-stutter-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",Inv)+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".log";
        string path=Path.Combine(folder,name);
        var created=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read,16384);
        if(!GetFileInformationByHandle(created.SafeFileHandle,out identity)){
            created.Dispose();throw new IOException();
        }
        logName=path;logLength=reported=0;
        return created;
    }
    static void Line(TextWriter output,Item r,long origin){
        output.Write(Us(r.at-origin));output.Write(',');
        output.Write(r.side==World?"world":r.side==Player?"player":"monitor");output.Write(',');
        output.Write(r.tag);output.Write(',');output.Write(Us(r.elapsed));output.Write(',');
        output.Write(r.n);output.Write(',');output.WriteLine(r.value);
    }
    void WriteWindow(long now,bool start,bool final){
        if(now<nextWrite)return;
        try{
            using var log=OpenLog();
            bool created=log.Position==0;
            // On reopening, the handle must still identify the file this
            // session created. Never truncate a substituted or linked file.
            if(start&&log.Position>FileBudget-512*1024){
                log.Position=0;log.SetLength(0);reported=0;
            }
            using(var writer=new StreamWriter(log,new UTF8Encoding(false),16384,true)){
                if(log.Position==0){
                    writer.WriteLine(FileMagic);
                    writer.WriteLine("# version="+ReleaseInfo.Current+" start="+began.ToString("O",Inv)+
                                     " logical_cpus="+Environment.ProcessorCount.ToString(Inv)+" sample_seconds=5");
                    writer.WriteLine("# times in microseconds from monitor start; CPU values in 0.001 logical core; memory and IO in bytes");
                    writer.WriteLine("# incident 1 render gap, 2 render, 3 update, 4 texture, 5 player tick gap, 6 capture, 7 compare/write, 8 play command");
                    writer.WriteLine("us,side,event,duration_us,number,value");
                }
                if(start||created){
                    writer.WriteLine("# incident "+incidents.ToString(Inv)+" local="+
                        began.AddSeconds((original.at-zero)/(double)Hz).ToString("yyyy-MM-dd HH:mm:ss.fff zzz",Inv));
                    Line(writer,new Item(original.at,MonitorSide,"incident",original.elapsed,originalReason,incidents),zero);
                    Line(writer,new Item(now,MonitorSide,"state",0,branch,selected),zero);
                    if(width>0)Line(writer,new Item(now,MonitorSide,"size",0,width,height),zero);
                    if(webProbe.at>0)Line(writer,new Item(now,MonitorSide,"web_age",now-webProbe.at,webProbe.n,webProbe.value),zero);
                }
                long min=initialSave-Hz*9;
                for(long i=Math.Max(reported,kept-History);i<kept;i++){
                    Item r=history[(int)(i&(History-1))];
                    if(r.at>=min)Line(writer,r,zero);
                }
                if(!start)Line(writer,new Item(now,MonitorSide,final?"exit":"tail",0,incidents),zero);
                writer.Flush();
                logLength=log.Position;
                reported=kept;
            }
            if(created)Prune();
        }catch{
            nextWrite=now+10*Hz;
        }
    }
    void Poll(LightResources142 resources,Action<string,int,long> record,bool last){
        fresh.Clear();
        ReadPlayer();
        ReadWorld();
        long now=Stopwatch.GetTimestamp();
        problem=default;reason=0;
        if(fresh.Count>1)fresh.Sort(ByTime.Instance);
        foreach(var row in fresh)Observe(row);
        FinishBatch(now);
        if(sampled==0||now-sampled>=5*Hz){
            sampled=now;
            resources.Sample(owners,record);
            for(int i=0;i<3;i++)Resource("player_gc",i,GC.CollectionCount(i));
            Keep(new Item(now,MonitorSide,"probe",Stopwatch.GetTimestamp()-now,owners.Length));
        }
        if(problem.at!=0){
            if(!saveActive){
                incidents++;
                original=problem;originalReason=reason;
                initialSave=problem.at;
                endSave=initialSave+5*Hz;
                saveActive=true;
                WriteWindow(now,true,false);
            }else{
                Keep(new Item(problem.at,MonitorSide,"peak",problem.elapsed,reason,incidents));
                endSave=Math.Min(initialSave+10*Hz,problem.at+5*Hz);
            }
        }
        if(saveActive&&(last||now>=endSave)){
            WriteWindow(now,false,last);
            saveActive=false;
        }
    }
    void RunLight(){
        try{
            // Invariant formatting is local to this dedicated writer.
            Thread.CurrentThread.CurrentCulture=Inv;
            using(var resources=new LightResources142()){
                Action<string,int,long> record=Resource;
                bool last=false;
                while(true){
                    Poll(resources,record,last);
                    if(last)break;
                    last=finish.WaitOne(1000);
                }
            }
        }catch{ /* The optional recorder must never take down gameplay. */ }
        finally{
            if(current==this)current=null;
            DisposeMap();
            try{finish.Dispose();}catch{}
        }
    }
}
