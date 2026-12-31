using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Called only by the Player's background recorder. Only the current process
// and the exact PID snapshot supplied by our own WebView2 environments are
// eligible. A sample opens no files and retains no process handles.
internal sealed class LightResources142 : IDisposable
{
    const string WebImage = "msedgewebview2.exe";
    const uint QueryLimitedInformation = 0x1000;
    const uint StillActive = 259;

    [StructLayout(LayoutKind.Sequential)]
    struct Io
    {
        internal long reads, writes, other, readBytes, writeBytes, otherBytes;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Counters
    {
        internal uint size, faults;
        internal UIntPtr peakWorking, working, peakPaged, paged, peakNonPaged, nonPaged,
            pageFile, peakPageFile, privateBytes;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Status
    {
        internal uint size, load;
        internal ulong physical, available, swap, freeSwap, virtualBytes, freeVirtual, extended;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern IntPtr GetCurrentProcess();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern int GetCurrentProcessId();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern IntPtr OpenProcess(uint access, bool inheritHandle, int pid);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool CloseHandle(IntPtr handle);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern unsafe bool QueryFullProcessImageNameW(IntPtr handle, uint flags, char* path, ref uint length);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetProcessTimes(IntPtr process, out long created, out long exited, out long kernel, out long user);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetProcessIoCounters(IntPtr process, out Io io);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetProcessHandleCount(IntPtr process, out int count);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool K32GetProcessMemoryInfo(IntPtr process, out Counters info, uint bytes);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GlobalMemoryStatusEx(ref Status memory);

    struct Point
    {
        internal long created, cpu, privateBytes;
        internal int handles;
        internal bool hasIo;
        internal Io io;
    }
    struct Group
    {
        internal int count, pairs, gpuPairs;
        internal long cpu, gpuCpu, handles, privateBytes;
        internal Io io;
        internal bool incompleteIo;

        internal void Add(Point now, Point old, bool gpu)
        {
            count++;
            handles=handles<0||now.handles<0 ? -1 : handles+now.handles;
            privateBytes=privateBytes<0||now.privateBytes<0 ? -1 : privateBytes+now.privateBytes;
            // PIDs can be recycled between polls. New arrivals contribute to
            // size immediately but have no trustworthy CPU or I/O baseline.
            if(old.created<=0||old.created!=now.created||now.cpu<old.cpu)return;
            pairs++;
            long delta=now.cpu-old.cpu;
            cpu+=delta;
            if(gpu){gpuPairs++;gpuCpu+=delta;}
            if(!old.hasIo||!now.hasIo||now.io.reads<old.io.reads||now.io.writes<old.io.writes||
               now.io.readBytes<old.io.readBytes||now.io.writeBytes<old.io.writeBytes)
            {
                incompleteIo=true;
                return;
            }
            io.reads+=now.io.reads-old.io.reads;
            io.writes+=now.io.writes-old.io.writes;
            io.readBytes+=now.io.readBytes-old.io.readBytes;
            io.writeBytes+=now.io.writeBytes-old.io.writeBytes;
        }

        internal void EmitIo(bool web, Action<string,int,long> record)
        {
            if(incompleteIo)return;
            record(web?"web_read":"game_read",(int)Math.Min(int.MaxValue,io.reads),io.readBytes);
            record(web?"web_write":"game_write",(int)Math.Min(int.MaxValue,io.writes),io.writeBytes);
        }
    }

    readonly HashSet<int> ids=new HashSet<int>(), gpu=new HashSet<int>();
    Dictionary<int,Point> previous=new Dictionary<int,Point>(), next=new Dictionary<int,Point>();
    int[] snapshot;
    Point game;
    long priorTick, priorTotal, priorIdle;
    bool disposed;

    // Match the basename in a short-lived native-name buffer. No path enters
    // a managed string, the history or the output. Truncated names are ignored.
    static unsafe bool Browser(IntPtr process)
    {
        const int Capacity=2048;
        char* buffer=stackalloc char[Capacity];
        uint count=Capacity;
        if(!QueryFullProcessImageNameW(process,1,buffer,ref count)||count>=Capacity)return false;
        int start=(int)count-WebImage.Length;
        if(start<1||buffer[start-1]!='\\')return false;
        for(int i=0;i<WebImage.Length;i++)
        {
            char c=buffer[start+i];
            if(c>='A'&&c<='Z')c=(char)(c+32);
            if(c!=WebImage[i])return false;
        }
        return true;
    }

    static unsafe bool Read(IntPtr handle, out Point p, long expectedCreation=0)
    {
        p=default;
        if(!GetProcessTimes(handle,out p.created,out _,out long kernel,out long user))return false;
        if(p.created<=0||(expectedCreation!=0&&p.created!=expectedCreation))return false;
        p.cpu=kernel+user;
        p.hasIo=GetProcessIoCounters(handle,out p.io);
        if(!GetProcessHandleCount(handle,out p.handles))p.handles=-1;
        p.privateBytes=K32GetProcessMemoryInfo(handle,out var mem,(uint)sizeof(Counters)) ?
            (long)mem.privateBytes.ToUInt64() : -1;
        return true;
    }

    void Collect(int[] roots, out Group group)
    {
        group=default;
        next.Clear();
        // MusicSite publishes a fresh, immutable array for every enumeration.
        // Between enumerations never accept a new occupant of a stale PID,
        // even when the replacement also happens to be a WebView2 process.
        bool fresh=roots!=snapshot;
        if(fresh)
        {
            snapshot=roots;
            ids.Clear();
            gpu.Clear();
            int self=GetCurrentProcessId();
            foreach(int token in roots??Array.Empty<int>())
            {
                if(token==0||token==int.MinValue)continue;
                int id=Math.Abs(token);
                if(id==self)continue;
                ids.Add(id);
                if(token<0)gpu.Add(id);
            }
        }
        foreach(int id in ids)
        {
            bool known=previous.TryGetValue(id,out var old);
            if(!fresh&&!known)continue;
            IntPtr handle=OpenProcess(QueryLimitedInformation,false,id);
            if(handle==IntPtr.Zero)continue;
            try
            {
                if((fresh&&!Browser(handle))||!Read(handle,out var point,fresh?0:old.created)||
                   !GetExitCodeProcess(handle,out uint code)||code!=StillActive)continue;
                group.Add(point,old,gpu.Contains(id));
                next.Add(id,point);
            }
            finally{CloseHandle(handle);}
        }
        var swap=previous;previous=next;next=swap;
    }

    // Process CPU is reported in thousandths of a logical core. Kernel
    // times use 100 ns while the common interval is measured by QPC.
    static long Cores(long ticks,long interval)=>
        (long)Math.Round(ticks*(double)Stopwatch.Frequency/(10000.0*interval));

    internal unsafe void Sample(int[] roots, Action<string,int,long> record)
    {
        if(disposed||record==null)return;
        try
        {
            long now=Stopwatch.GetTimestamp();
            long interval=priorTick!=0&&now>priorTick ? now-priorTick : 0;
            int ms=(int)Math.Min(int.MaxValue,Math.Round(interval*1000.0/Stopwatch.Frequency));
            priorTick=now;

            var memory=new Status{size=(uint)sizeof(Status)};
            if(GlobalMemoryStatusEx(ref memory))record("system_memory",(int)memory.load,(long)memory.available);
            if(GetSystemTimes(out var idle,out var kernel,out var user))
            {
                // Kernel time includes idle. These times refer to the current
                // processor group on machines with more than 64 processors.
                long total=kernel+user, elapsed=total-priorTotal, quiet=idle-priorIdle;
                if(ms>0&&priorTotal!=0&&elapsed>0&&quiet>=0&&quiet<=elapsed)
                    record("system_cpu",ms,(long)Math.Round(100000.0*(elapsed-quiet)/elapsed));
                priorTotal=total;
                priorIdle=idle;
            }
            else priorTotal=0;

            if(Read(GetCurrentProcess(),out var self))
            {
                var current=new Group();
                current.Add(self,game,false);
                game=self;
                record("game",self.handles,self.privateBytes);
                if(ms>0&&current.pairs!=0)
                {
                    record("game_cpu",ms,Cores(current.cpu,interval));
                    current.EmitIo(false,record);
                }
            }
            else game=default;

            Collect(roots,out var web);
            bool stale=web.count==0&&ids.Count!=0;
            record("web",web.count,stale?-1:web.privateBytes);
            record("web_handles",ids.Count,stale?-1:web.handles);
            if(ms>0)
            {
                if(web.pairs!=0||ids.Count==0)
                {
                    record("web_cpu",web.pairs,Cores(web.cpu,interval));
                    web.EmitIo(true,record);
                }
                // This is the CPU used by the GPU process, not GPU utilization.
                if(web.gpuPairs!=0||gpu.Count==0)
                    record("web_gpu_cpu",web.gpuPairs,Cores(web.gpuCpu,interval));
            }
        }
        catch
        {
            // A failed sample must not end the recorder or join disjoint spans.
            Reset();
        }
    }

    void Reset()
    {
        ids.Clear();gpu.Clear();previous.Clear();next.Clear();
        snapshot=null;
        priorTick=priorTotal=priorIdle=0;
        game=default;
    }

    public void Dispose()
    {
        disposed=true;
        Reset();
    }
}
