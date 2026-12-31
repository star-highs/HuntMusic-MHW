using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

// Optional WDDM counters. Instantiated by the Player trace writer only,
// never on the UI, media, hotkey or rendering thread.
internal sealed partial class Perf141
{
    GpuCounters141 gpu141;
    bool gpuUnavailable141;

    partial void WriteGpu141(StreamWriter output, long time, int game, int[] web)
    {
        if (gpuUnavailable141) return;
        try
        {
            if (gpu141 == null) gpu141 = new GpuCounters141(game);
            gpu141.Collect(web);
            foreach (bool browser in new[] { false, true })
            {
                int busiest;
                long bytes;
                if (gpu141.Values(browser, out busiest, out bytes))
                    Write(output, time, browser ? "web_gpu" : "game_gpu", 0, busiest, bytes);
            }
        }
        catch
        {
            gpuUnavailable141 = true;
            CloseGpu141();
        }
    }

    partial void CloseGpu141()
    {
        try { gpu141?.Dispose(); } catch { }
        gpu141 = null;
    }
}

internal sealed class GpuCounters141 : IDisposable
{
    // PDH_FMT_COUNTERVALUE_ITEM_W on x64. Buffer is shared across counter reads.
    [StructLayout(LayoutKind.Sequential)]
    struct Entry
    {
        public IntPtr Name;
        public uint Status;
        public double Value;
    }
    const int Capacity = 64 * 1024;
    static readonly int Stride = Marshal.SizeOf<Entry>();
    IntPtr query, buffer;
    readonly int game;
    readonly Dictionary<int,Pair> counters = new Dictionary<int,Pair>();
    sealed class Pair
    {
        internal string Prefix;
        internal IntPtr Memory, Engine;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("pdh.dll", ExactSpelling=true)]
    static extern uint PdhOpenQueryW(IntPtr source, UIntPtr data, out IntPtr query);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("pdh.dll", ExactSpelling=true, CharSet=CharSet.Unicode)]
    static extern uint PdhAddEnglishCounterW(IntPtr query, string path, UIntPtr data, out IntPtr counter);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("pdh.dll", ExactSpelling=true)]
    static extern uint PdhCollectQueryData(IntPtr query);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("pdh.dll", ExactSpelling=true)]
    static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, out uint entries, IntPtr data);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("pdh.dll", ExactSpelling=true)]
    static extern uint PdhRemoveCounter(IntPtr counter);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("pdh.dll", ExactSpelling=true)]
    static extern uint PdhCloseQuery(IntPtr query);

    internal GpuCounters141(int game)
    {
        this.game = game;
        try
        {
            if (game <= 0 || IntPtr.Size != 8 || Stride != 24 ||
                PdhOpenQueryW(IntPtr.Zero, UIntPtr.Zero, out query) != 0 || query == IntPtr.Zero)
                throw new InvalidOperationException();
            buffer = Marshal.AllocHGlobal(Capacity);
            Add(game);
            if (counters[game].Memory == IntPtr.Zero && counters[game].Engine == IntPtr.Zero)
                throw new InvalidOperationException();
        }
        catch { Dispose(); throw; }
    }

    IntPtr Open(string path)
    {
        IntPtr counter;
        return PdhAddEnglishCounterW(query, path, UIntPtr.Zero, out counter) == 0 ? counter : IntPtr.Zero;
    }

    void Add(int id)
    {
        string instance = "pid_"+id.ToString(CultureInfo.InvariantCulture)+"_";
        counters[id] = new Pair {
            Prefix = instance,
            Memory = Open(@"\GPU Process Memory("+instance+@"*)\Dedicated Usage"),
            Engine = Open(@"\GPU Engine("+instance+@"*)\Utilization Percentage")
        };
    }

    internal void Collect(int[] web)
    {
        // No global wildcard. Keep the game series across WebView restarts.
        var gone = new List<int>();
        foreach (var item in counters)
            if (item.Key != game && Array.IndexOf(web, item.Key) < 0)
                gone.Add(item.Key);
        foreach (int id in gone)
        {
            var pair = counters[id];
            if (pair.Memory != IntPtr.Zero) PdhRemoveCounter(pair.Memory);
            if (pair.Engine != IntPtr.Zero) PdhRemoveCounter(pair.Engine);
            counters.Remove(id);
        }
        foreach (int id in web)
            if (id > 0 && !counters.ContainsKey(id)) Add(id);
        valid = PdhCollectQueryData(query) == 0;
    }

    bool valid;
    internal bool Values(bool web, out int percentTimes1000, out long bytes)
    {
        bytes = -1;
        percentTimes1000 = -1;
        if (!valid) return false;
        foreach (var item in counters)
        {
            if (web == (item.Key == game)) continue;
            var pair = item.Value;
            double usage = Read(pair.Memory, pair.Prefix, true);
            double peak = Read(pair.Engine, pair.Prefix, false);
            if (usage >= 0) bytes = Math.Max(0L,bytes) + (long)usage;
            if (peak >= 0) percentTimes1000 = Math.Max(percentTimes1000,(int)Math.Round(1000 * Math.Min(100,peak)));
        }
        return bytes >= 0 || percentTimes1000 >= 0;
    }

    double Read(IntPtr counter, string instance, bool sum)
    {
        uint size = Capacity, count;
        if (counter == IntPtr.Zero || PdhGetFormattedCounterArrayW(counter, 0x200, ref size, out count, buffer) != 0 ||
            count > Capacity / Stride) return -1;
        double result = -1;
        for (int i=0; i<count; i++)
        {
            var entry = Marshal.PtrToStructure<Entry>(IntPtr.Add(buffer, i*Stride));
            if (entry.Status > 1 || entry.Name == IntPtr.Zero || !(entry.Value >= 0) || double.IsInfinity(entry.Value))
                continue;
            if (!string.Equals(instance, Marshal.PtrToStringUni(entry.Name, instance.Length), StringComparison.OrdinalIgnoreCase))
                continue;
            result = sum ? Math.Max(result,0)+entry.Value : Math.Max(result,entry.Value);
        }
        return result;
    }

    public void Dispose()
    {
        valid = false;
        if (buffer != IntPtr.Zero) { Marshal.FreeHGlobal(buffer); buffer = IntPtr.Zero; }
        if (query != IntPtr.Zero) { PdhCloseQuery(query); query = IntPtr.Zero; }
    }
}
