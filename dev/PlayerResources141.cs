using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

internal sealed partial class Perf141
{
    [StructLayout(LayoutKind.Sequential)]
    struct Io141
    {
        internal ulong reads, writes, other, bytesRead, bytesWritten, bytesOther;
    }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetProcessIoCounters(IntPtr process, out Io141 io);

    long total141, idle141;
    Io141 io141;
    bool seenIo141;
    Process helper141, observed141;
    int generation141;

    // Never enumerate desktop applications. Only the Process that DesktopPipe
    // created is eligible, and only while its own transport is still open.
    internal static void Desktop141(Process helper, bool active)
    {
        var t=target;
        if(t==null||helper==null)return;
        if(active)Volatile.Write(ref t.helper141,helper);
        else Interlocked.CompareExchange(ref t.helper141,null,helper);
    }

    partial void WritePlatform141(StreamWriter output, long time, Process self)
    {
        // GetSystemTimes counts idle as kernel time. Include all work in the
        // current processor group, without learning any other process identity.
        try
        {
            if(GetSystemTimes(out var idle,out var kernel,out var user))
            {
                long total=kernel+user, span=total-total141, quiet=idle-idle141;
                if(total141!=0 && span>0 && quiet>=0 && quiet<=span)
                    Write(output,time,"system_cpu",0,0,(long)Math.Round((span-quiet)*100000.0/span));
                idle141=idle;
                total141=total;
            }
        }
        catch { }
        // All writes attributed to the game process, including pipes. The
        // Player's own JPEG bytes are measured separately at publication.
        try
        {
            if(GetProcessIoCounters(self.Handle,out var io))
            {
                if(seenIo141 && io.writes>=io141.writes && io.bytesWritten>=io141.bytesWritten)
                    Write(output,time,"game_write",0,(int)Math.Min((ulong)int.MaxValue,io.writes-io141.writes),
                          (long)Math.Min((ulong)long.MaxValue,io.bytesWritten-io141.bytesWritten));
                io141=io;
                seenIo141=true;
            }
        }
        catch { }
        var helper=Volatile.Read(ref helper141);
        if(helper!=observed141){observed141=helper;generation141++;}
        if(helper==null)return;
        try
        {
            if(helper.HasExited)return;
            helper.Refresh();
            int handles=helper.HandleCount;
            long memory=helper.PrivateMemorySize64, cpu=helper.TotalProcessorTime.Ticks/10;
            if(Volatile.Read(ref helper141)!=helper)return;
            Write(output,time,"desktop",0,handles,memory);
            Write(output,time,"desktop_cpu_us",0,generation141,cpu);
        }
        catch { } // The user may have closed client mode during a sample.
    }
}
