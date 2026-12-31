// Isolated hardware check for Windows machines with WDDM counters enabled.
// Exercise the actual Player DLL with two test-owned D3D devices.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class GpuProbe
{
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("d3d11.dll", ExactSpelling=true)]
    static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr software, uint flags,
        IntPtr levels, uint count, uint sdk, out IntPtr device, out uint level, out IntPtr context);

    static bool Sample(MethodInfo values, object counters, bool child, bool expect)
    {
        object[] args={ child, 0, 0L };
        bool ok=(bool)values.Invoke(counters,args);
        int peak=(int)args[1];
        long memory=(long)args[2];
        Console.WriteLine("{0} valid={1} peak={2:F3}% dedicated={3}", child?"child":"self",ok,peak/1000d,memory);
        if (!expect && (ok || peak!=-1 || memory!=-1)) throw new Exception("Unowned GPU data leaked");
        return !expect || (ok && peak>=0 && peak<=100000 && memory>=0);
    }

    static void Platform(string path)
    {
        var type=Assembly.LoadFrom(path).GetType("Perf141",true);
        const BindingFlags instance=BindingFlags.Instance|BindingFlags.NonPublic;
        const BindingFlags shared=BindingFlags.Static|BindingFlags.NonPublic;
        var probe=Activator.CreateInstance(type,instance,null,new object[]{".","player"},null);
        var current=type.GetField("target",shared);
        var attach=type.GetMethod("Desktop141",shared);
        var collect=type.GetMethod("WritePlatform141",instance);
        using (var self=Process.GetCurrentProcess())
        using (var child=Process.Start(new ProcessStartInfo(self.MainModule.FileName,"wait"){
                RedirectStandardInput=true,CreateNoWindow=true,UseShellExecute=false }))
        using (var stream=new MemoryStream())
        using (var writer=new StreamWriter(stream,new UTF8Encoding(false),1024,true))
        {
            try
            {
                void Bind(bool active)=>attach.Invoke(null,new object[]{child,active});
                void Sample(long t)=>collect.Invoke(probe,new object[]{writer,t,self});
                Bind(true); // disabled
                if(type.GetField("helper141",instance).GetValue(probe)!=null)throw new Exception("Default sampling");
                current.SetValue(null,probe);
                Sample(1);
                Bind(true);Sample(2);
                string scratch=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"io-"+Guid.NewGuid().ToString("N")+".tmp");
                using(var temp=new FileStream(scratch,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose)){
                    temp.Write(new byte[8192],0,8192);temp.Flush();
                }
                Thread.Sleep(140);Sample(3);
                Bind(false);Sample(4);
                writer.Flush();
                var rows=Encoding.UTF8.GetString(stream.ToArray()).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)
                    .Select(s=>s.Trim().Split(',')).ToArray();
                if(!rows.All(s=>s.Length==5) || !rows.Any(s=>s[1]=="game_write" && long.Parse(s[4])>=8192) ||
                   !rows.Any(s=>s[1]=="system_cpu" && long.Parse(s[4])>=0 && long.Parse(s[4])<=100000) ||
                   !rows.Where(s=>s[1]=="desktop").Select(s=>s[0]).SequenceEqual(new[]{"2","3"}) ||
                   !rows.Where(s=>s[1]=="desktop_cpu_us").Select(s=>s[0]).SequenceEqual(new[]{"2","3"}))
                    throw new Exception("Missing or stale resource samples");
                Console.WriteLine("PASS actual Player resource writer, aggregate CPU, test-process I/O and owned helper lifecycle");
            }
            finally
            {
                current.SetValue(null,null);
                ((IDisposable)type.GetField("close",instance).GetValue(probe)).Dispose();
                child.StandardInput.Close();
                if(!child.WaitForExit(5000))throw new Exception("Helper did not exit");
            }
        }
    }

    static void Main(string[] args)
    {
        if(args.Length==1&&args[0]=="wait"){Console.ReadLine();return;}
        if(args.Length>=1){
            Platform(args[0]);
            if(args.Length>1&&args[1]=="resources")return;
        }
        IntPtr device,context;
        uint level;
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero,1,IntPtr.Zero,0,IntPtr.Zero,0,7,out device,out level,out context));
        try
        {
            if (args.Length==0)
            {
                Console.WriteLine("ready");
                Console.ReadLine();
                return;
            }
            var type=Assembly.LoadFrom(args[0]).GetType("GpuCounters141",true);
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var collect=type.GetMethod("Collect",flags);
            var values=type.GetMethod("Values",flags);
            using (var self=Process.GetCurrentProcess())
            using (var counters=(IDisposable)Activator.CreateInstance(type,flags,null,new object[]{ self.Id },null))
            using (var child=Process.Start(new ProcessStartInfo(self.MainModule.FileName){
                RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true,UseShellExecute=false }))
            {
                try
                {
                    var ready=child.StandardOutput.ReadLineAsync();
                    if (!ready.Wait(10000)||ready.Result!="ready") throw new Exception("D3D child failed");
                    object[] noChildren={new int[0]}, oneChild={new[]{child.Id,child.Id,0,-1}};
                    collect.Invoke(counters,noChildren);
                    Sample(values,counters,true,false);
                    collect.Invoke(counters,oneChild);
                    bool both=false;
                    for(int i=0;i<6&&!both;i++)
                    {
                        Thread.Sleep(500);
                        collect.Invoke(counters,oneChild);
                        both=Sample(values,counters,false,true) & Sample(values,counters,true,true);
                    }
                    if(!both)throw new Exception("WDDM counters unavailable or invalid");
                    collect.Invoke(counters,noChildren);
                    Sample(values,counters,true,false);
                    if(!Sample(values,counters,false,true))throw new Exception("Lost game series");
                    Console.WriteLine("PASS Player GPU counters, own and child, owner removed while still alive");
                }
                finally
                {
                    child.StandardInput.Close();
                    if(!child.WaitForExit(5000))throw new Exception("D3D child did not exit");
                }
            }
        }
        finally
        {
            Marshal.Release(context);
            Marshal.Release(device);
        }
    }
}
