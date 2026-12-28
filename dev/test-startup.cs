using System;
using System.Collections;
using System.IO.MemoryMappedFiles;
using System.Reflection;
using System.Threading;
using ImGuiNET;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Rendering;

class TestStartup
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static object Get(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Private | BindingFlags.Public).Invoke(target, args);
    static void Check(bool test, string name) { if (!test) throw new Exception(name); }

    static void Stages(Type type)
    {
        object guard = Activator.CreateInstance(type);
        void stage(uint level, long at) => Call(guard, "ObserveStage", level, at);
        bool entered() => (bool)Call(guard, "get_Entered");
        long ms = 0;
        foreach (uint level in new uint[]{0,100,200,407,408,uint.MaxValue})
            for (int i=0;i<500;i++) stage(level, ms+=100);
        Check(!entered(), "title and creation stay local indefinitely");
        for (int i=0;i<9;i++) stage(301, ms+=100);
        for (int i=0;i<9;i++) stage(302, ms+=100);
        stage(302, ms+=9000);
        for (int i=0;i<9;i++) stage(302, ms+=100);
        Check(!entered(), "map change and long load interrupt stability");
        stage(302, ms+=100);
        Check(entered(), "stable hub");
        foreach (uint level in new uint[]{101,201,305,417,504,506})
        {
            guard = Activator.CreateInstance(type);
            for (int i=0;i<12;i++) stage(level, ms+=100);
            Check(entered(), "ready on stage "+level);
        }
        Console.WriteLine("PASS title, loading, character creation, map changes, stalled frames, hub, hunt and training");
    }

    static unsafe void Main()
    {
        var asm = Assembly.LoadFrom("release/nativePC/plugins/CSharp/HuntMusicWorld.dll");
        Stages(asm.GetType("WorldStartup",true));
        var world = Activator.CreateInstance(asm.GetType("HuntMusic.WorldLyrics",true));
        using var channel = (IDisposable)Activator.CreateInstance(asm.GetType("VerseChannel"),new object[]{Environment.ProcessId});
        using var screen = (IDisposable)Activator.CreateInstance(asm.GetType("HuntMusic.Screen22"),true);
        using var hud = (IDisposable)Get(world,"hud5");
        Set(world,"pipe",channel);
        Set(world,"screen",screen);
        var mem = (MemoryMappedViewAccessor)Get(Get(screen,"bus"),"mem");
        var update = (Action<float>)world.GetType().GetMethod("OnUpdate").CreateDelegate(typeof(Action<float>),world);
        var render = (Action)world.GetType().GetMethod("OnImGuiFreeRender").CreateDelegate(typeof(Action),world);
        bool local() => mem.ReadInt64(0)==0 && mem.ReadInt32(20)==0 && mem.ReadInt64(24)==0;

        // The SPL accessor reads a simulated sMhArea in this test process only.
        // No game functions are initialized. The game, COM objects and GPU are absent.
        const BindingFlags Static = BindingFlags.Static|BindingFlags.NonPublic;
        var singletons = (IDictionary)typeof(SingletonManager).GetField("Singletons",Static).GetValue(null);
        typeof(SingletonManager).GetField("_initialized",Static).SetValue(null,true);
        singletons["sMhArea"] = null;
        update(.016f);
        render();
        Check(local() && (bool)Call(channel,"get_Ready"),"connected locally with no area and no ImGui context");
        byte* area = stackalloc byte[65536];
        new Span<byte>(area,65536).Clear();
        singletons["sMhArea"] = new MtObject((nint)area);
        uint* stage = (uint*)(area+54056);
        *stage = 407;
        Check((uint)Area.CurrentStage==407,"SPL stage fixture layout");
        void resume()
        {
            for (int i=0;i<25 && local();i++){render();Thread.Sleep(25);}
            Check(mem.ReadInt64(0)>0,"panel handshake automatically restored");
        }

        var context = ImGui.CreateContext();
        var io = ImGui.GetIO();
        try
        {
            // Tokens stand in for opaque backend identities, never dereferenced.
            io.BackendRendererUserData=(nint)1;
            io.Fonts.SetTexID((nint)11);
            for (int i=0;i<600;i++)
            {
                if (i==2 || i==500) io.Fonts.SetTexID((nint)(i+100));
                update(.016f);
                render();
                Check(local(),"no startup mirror heartbeat");
            }
            Check(Get(hud,"bus")==null && (int)Get(world,"frame30")==0,"no HUD or lyrics");
            *stage = 302;
            for (int i=0;i<18 && !(bool)Call(Get(world,"startup"),"get_Entered");i++)
            {
                Thread.Sleep(110);
                update(.11f);
                render();
                Check(local(),"no early handshake");
            }
            resume();
            Check(Get(hud,"bus")!=null && (int)Get(world,"frame30")>0,"HUD and lyrics resumed");
            Console.WriteLine("PASS 600 startup renders, two backend changes, channel online, mirror withheld until stable area and renderer");

            Set(screen,"current",new TextureHandle(21));
            Call(screen,"Retire");
            Set(screen,"current",new TextureHandle(22));
            Set(screen,"id",7);
            mem.Write(20L,7);
            mem.Write(24L,mem.ReadInt64(0));
            Set(hud,"tex",new TextureHandle(31));
            Call(hud,"Drop");
            Set(hud,"tex",new TextureHandle(32));
            var sheets=(IDictionary)Get(world,"sheets");
            sheets.Add(9,Activator.CreateInstance(world.GetType().GetNestedType("Sheet30",BindingFlags.NonPublic),true));
            io.Fonts.SetTexID((nint)51);
            render();
            Check(local() && (int)Get(screen,"id")==0 && (TextureHandle)Get(screen,"current")==TextureHandle.Invalid,
                "discard old panel and acknowledgment");
            Check((TextureHandle)Get(hud,"tex")==TextureHandle.Invalid && sheets.Count==0,"discard HUD and glyphs");
            Check((int)Call(Get(screen,"old"),"get_Count")==0 && (int)Call(Get(hud,"retired"),"get_Count")==0,
                "discard deferred stale handles");
            resume();
            io.BackendRendererUserData=(nint)2;
            render();
            Check(local(),"changed backend with same font and size");
            resume();
            io.Fonts.SetTexID(0);
            render();
            Check(local(),"zero font texture");
            io.Fonts.SetTexID((nint)51);
            resume();
            Console.WriteLine("PASS real ImGui context, reset at identical size, invalid font, cleared cached and deferred textures, automatic resume");
        }
        finally
        {
            io.BackendRendererUserData=0;
            io.Fonts.SetTexID(0);
            ImGui.DestroyContext(context);
        }
    }
}
