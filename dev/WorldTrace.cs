using System;
using System.IO;
using System.Diagnostics;
using System.Threading;

// No per-frame file access in normal builds. Opt in using the diagnostic overlay.
internal sealed class QuestTrace {
    readonly string file;
    readonly object gate=new object();
    readonly int[] seen=new int[19];
    readonly string mode;
    long updated,rendered;
    internal bool SkipHud=>mode=="no-hud";
    internal bool SkipLyrics=>mode=="no-lyrics";
    internal bool SkipSample=>mode=="no-sample";
    internal bool SkipScreen=>mode=="no-screen";
    internal QuestTrace():this(Path.GetDirectoryName(Environment.ProcessPath),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)){}
    internal QuestTrace(string game,string local){
        try{
            string marker=Path.Combine(game,"nativePC","HuntMusicMod","quest-diagnostics.txt");
            if(!File.Exists(marker))return;
            string value=File.ReadAllText(marker).Trim();
            // Keep component isolation for legacy profiles, without any sampler.
            if(value is "perf-no-hud" or "perf-no-sample" or "perf-no-lyrics" or "perf-no-screen")value=value.Substring(5);
            mode=value is "no-hud" or "no-sample" or "no-lyrics" or "no-screen"?value:"trace";
            string dir=Path.Combine(local,"HuntMusic","MHW");
            Directory.CreateDirectory(dir);
            file=Path.Combine(dir,"quest-trace.log");
            if(File.Exists(file)&&new FileInfo(file).Length>524288)File.WriteAllText(file,"");
            Mark(0,0,"load "+mode);
        }catch{file=null;}
    }
    // Only report presence of the two named native plugins, never the process inventory.
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string name);
    static string Plugins(){
        try{
            bool auto=GetModuleHandle("AutoReady.dll")!=IntPtr.Zero;
            bool music=GetModuleHandle("HuntMusicMain.dll")!=IntPtr.Zero;
            return $" AutoReady={auto} HuntMusicMain={music}";
        }catch{return " modules=unknown";}
    }
    internal void Done(bool sample){
        if(file==null)return;
        if(sample)Interlocked.Exchange(ref updated,Stopwatch.GetTimestamp());
        else Interlocked.Exchange(ref rendered,Stopwatch.GetTimestamp());
    }
    internal void Mark(int slot,int epoch,string stage){
        if(file==null||Volatile.Read(ref seen[slot])==epoch+1)return;
        lock(gate){
            if(seen[slot]==epoch+1)return;
            seen[slot]=epoch+1;
            try{
                if(slot==0&&(epoch==0||stage=="OnQuestDepart"))stage+=Plugins();
                long now=Stopwatch.GetTimestamp();
                long Age(long t)=>t==0?-1:(now-t)*1000/Stopwatch.Frequency;
                File.AppendAllText(file,$"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} pid={Environment.ProcessId} thread={Environment.CurrentManagedThreadId} epoch={epoch} {stage} sampleAgeMs={Age(Interlocked.Read(ref updated))} renderAgeMs={Age(Interlocked.Read(ref rendered))}\r\n");
            }catch{}
        }
    }
}
