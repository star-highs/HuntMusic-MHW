// Two synthetic draws in a fresh process. No game, GPU, player, network or worker.
using System;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using ImGuiNET;

static class FirstVerse
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static void Set(object obj, string key, object value) => obj.GetType().GetField(key, All).SetValue(obj, value);

    public static unsafe void Check(Assembly asm, bool prepare)
    {
        var world = asm.GetType("HuntMusic.WorldLyrics", true);
        var layer = world.GetNestedType("Layer26", BindingFlags.NonPublic);
        var frame = world.GetNestedType("Frame", BindingFlags.NonPublic);
        var draw = layer.GetMethod("Draw", All);
        var select = world.GetMethod("SelectLayer39", All);
        var first = world.GetMethod("PrepareLyrics142", All);
        if (prepare && first == null) throw new Exception("No cold-start preparation");
        if (ImGui.GetCurrentContext() != IntPtr.Zero) throw new Exception("Expected a cold renderer");
        var timer = Stopwatch.StartNew();
        if (prepare) first.Invoke(null, null);
        timer.Stop();
        if (ImGui.GetCurrentContext() != IntPtr.Zero) throw new Exception("Preparation touched renderer");
        double init = timer.Elapsed.TotalMilliseconds;
        var host = Activator.CreateInstance(world);
        using var hud = (IDisposable)world.GetField("hud5", All).GetValue(host);
        var ctx = ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO();
            io.NativePtr->IniFilename = null;
            io.Fonts.AddFontDefault();
            if (!io.Fonts.Build()) throw new Exception("Font setup");
            io.DisplaySize = new Vector2(1920, 1080);
            var view = Matrix4x4.CreateLookAt(new Vector3(0,175,450), new Vector3(0,130,0), Vector3.UnitY);
            var proj = Matrix4x4.CreatePerspectiveFieldOfView(.94f,16f/9f,1f,50000f);
            var line = Activator.CreateInstance(asm.GetType("VerseChannel+Verse", true));
            Set(line,"key",1); Set(line,"play",true); Set(line,"smooth",true);
            Set(line,"range",true); Set(line,"nextAt",3000);
            Set(line,"text","First frame"); Set(line,"next","Second frame");
            Set(line,"beats",new ushort[]{0,180,360,540,720,900,1080,1260,1440,1620,1800});
            Set(line,"duration",3800L); Set(line,"voice",3000); Set(line,"fade",3035);
            long stamp=Stopwatch.GetTimestamp();
            Set(line,"ticks",stamp); Set(line,"elapsed",660L);
            var f=Activator.CreateInstance(frame,new object[]{0,line,Vector3.Zero,-Vector3.UnitZ,Vector3.Zero,view,proj});
            object current=null;
            double[] ms=new double[2];
            for (int i=0;i<2;i++)
            {
                ImGui.NewFrame();
                timer.Restart();
                if(i==0){
                    select.Invoke(host,new object[]{line,stamp});
                    current=world.GetField("now26",All).GetValue(host);
                    Set(current,"line",line);
                }
                draw.Invoke(current,new object[]{f,stamp,default(Vector4)});
                timer.Stop();
                ms[i]=timer.Elapsed.TotalMilliseconds;
                if(ImGui.GetBackgroundDrawList().VtxBuffer.Size==0)throw new Exception("Missing text");
                ImGui.EndFrame();
            }
            Console.WriteLine($"PASS isolated lyrics setup {init:F2} ms, first {ms[0]:F2} ms, next {ms[1]:F2} ms");
        }
        finally {ImGui.DestroyContext(ctx);}
    }
}
