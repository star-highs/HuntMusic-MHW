// One low-rate worker in the Player. The rendering plug-in only publishes
// fixed-size numeric observations to a process-local, page-file backed map.
// No UI messages, waits for the reader or file IO in the render callback.
internal sealed partial class Light142 {
    const int Slots=4096, Stride=40, Header=64;
    const long MaxSerial=1L<<53;
    static readonly long Hz=Stopwatch.Frequency;
    static volatile Light142 current;
    internal static bool Enabled=>current!=null;
    readonly object gate=new object();
    readonly bool world;
    readonly long zero=Stopwatch.GetTimestamp();
    readonly string folder;
    readonly DateTimeOffset began=DateTimeOffset.Now;
    MemoryMappedFile mapping;
    MemoryMappedViewAccessor shared;
    long serial,nextGC,lastPulse;
    int focus=-1,missed;
    volatile bool stopped;
    volatile int[] owners=Array.Empty<int>();

    // Wire codes are version-specific. Never put arbitrary strings, raw paths,
    // media ids, addresses or user-supplied text in the shared channel.
    static readonly string[] tags={
        "", "render","sample","texture_load","texture_error","cover_load","cover_error",
        "glyph_load","glyph_error","verse","epoch","device","world_gc","lost","world_start","world_end"
    };
    static int Code(string name){
        if(name=="render")return 1;
        if(name=="sample")return 2;
        switch(name){
            case "texture_load":return 3;
            case "texture_error":return 4;
            case "cover_load":return 5;
            case "cover_error":return 6;
            case "glyph_load":return 7;
            case "glyph_error":return 8;
            case "verse":return 9;
            case "epoch":return 10;
            case "device":return 11;
            default:return 0;
        }
    }
    Light142(string local,bool isWorld){
        world=isWorld;
        folder=Path.Combine(local,"HuntMusic","MHW","stutters");
        using(var p=Process.GetCurrentProcess()){
            string key="Local\\HuntMusic.Light142."+p.Id+"-"+p.StartTime.ToUniversalTime().Ticks;
            long bytes=Header+Slots*Stride;
            try{
                mapping=MemoryMappedFile.CreateOrOpen(key,bytes);
                shared=mapping.CreateViewAccessor(0,bytes);
                long previous=shared.ReadInt64(0);
                if(world&&previous>0&&previous<MaxSerial)serial=previous;
            }catch{DisposeMap();}
        }
    }
    internal static void Open(string local,bool isWorld){
        if(current!=null)return;
        Light142 t=null;
        try{
            t=new Light142(local,isWorld);
            if(isWorld&&t.shared==null)return;
            current=t;
            if(isWorld)t.Publish(14,Stopwatch.GetTimestamp(),0,0,0);
            else t.StartLogger();
        }catch{
            if(current==t)current=null;
            t?.DisposeMap();
        }
    }
    void DisposeMap(){
        try{shared?.Dispose();}catch{}
        try{mapping?.Dispose();}catch{}
        shared=null;mapping=null;
    }
    internal static void Stop(){
        var t=current;
        if(t==null)return;
        current=null;
        try{
            lock(t.gate){
                t.stopped=true;
                if(t.world){
                    try{t.Publish(15,Stopwatch.GetTimestamp(),0,0,0);}
                    finally{t.DisposeMap();}
                }else t.StopLogger();
            }
        }catch{}
    }
    internal static void Owners(int[] ids){
        var t=current;
        if(t!=null&&ids!=null)t.owners=ids;
    }
    // Piggyback on the existing panel tick and foreground comparison. No
    // new UI timer or thread sampling. Discard focus transitions and resumes.
    internal static void Pulse(bool foreground){
        var t=current;
        if(t==null||t.world)return;
        long now=Stopwatch.GetTimestamp(),last=t.lastPulse;
        t.lastPulse=now;
        int state=foreground?1:0;
        if(state!=t.focus){
            t.focus=state;
            Mark("focus",0,state,0);
        }else if(foreground&&last!=0&&now-last>=Hz/20&&now-last<Hz*5)
            Mark("ui_gap",last,0,0);
    }
    internal static void Mark(string name,long start,int n,long value){
        var t=current;
        if(t==null||t.stopped)return;
        long now=Stopwatch.GetTimestamp();
        long elapsed=start>0&&now>start?now-start:0;
        if(!t.world){t.PlayerMark(name,now,elapsed,n,value);return;}
        int code=Code(name);
        // Only expensive update callbacks need individual timings. The
        // rendered intervals remain continuous even with this filter.
        if(code==0||(code==2&&elapsed<Hz/1000))return;
        if(!Monitor.TryEnter(t.gate)){Interlocked.Increment(ref t.missed);return;}
        try{
            if(t.stopped||t.shared==null)return;
            t.Publish(code,now,elapsed,n,value);
            if(code==1&&now>=t.nextGC){
                t.nextGC=now+Hz*5;
                for(int i=0;i<3;i++)t.Publish(12,now,0,i,GC.CollectionCount(i));
                int lost=Interlocked.Exchange(ref t.missed,0);
                if(lost>0)t.Publish(13,now,0,lost,0);
            }
        }catch{t.stopped=true;}
        finally{Monitor.Exit(t.gate);}
    }
    static long Slot(long id)=>Header+((id-1)&(Slots-1))*Stride;
    void Publish(int code,long at,long elapsed,int n,long value){
        if(shared==null)return;
        long id=++serial,offset=Slot(id);
        shared.Write(offset,-id);
        Thread.MemoryBarrier();
        shared.Write(offset+8,at);
        shared.Write(offset+16,elapsed);
        shared.Write(offset+24,code);
        shared.Write(offset+28,n);
        shared.Write(offset+32,value);
        Thread.MemoryBarrier();
        shared.Write(offset,id);
        shared.Write(0L,id);
    }
    partial void StartLogger();
    partial void StopLogger();
    partial void PlayerMark(string name,long at,long elapsed,int n,long value);
}
