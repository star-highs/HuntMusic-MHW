using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Reflection;
#if PLAYER
using System.Drawing;
using System.Runtime.Serialization;
#else
using System.Numerics;
using ImGuiNET;
using SharpPluginLoader.Core.Rendering;
#endif

class TestAspect
{
    // width, height, mode, expected panel size, expected effective HUD and lyric viewport
    static readonly int[][] Cases = {
        new[]{1920,1080,16, 1616,909, 1920,1080},
        new[]{2560,1440,16, 1920,1080, 2560,1440},
        new[]{3440,1440,21, 2520,1080, 3440,1440},
        new[]{2560,1080,21, 2121,909, 2560,1080},
        new[]{2560,1440,21, 2163,927, 2560,1097},
        new[]{3440,1440,16, 1920,1080, 2560,1440},
        new[]{1280,720,16, 1072,603, 1280,720},
        new[]{1919,1079,21, 1617,693, 1919,822},
    };
    const BindingFlags All = BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    static object Call(object target,string name,params object[] args) =>
        (target as Type ?? target.GetType()).GetMethod(name,All).Invoke(target is Type?null:target,args);
    static object Get(object obj,string name)=>obj.GetType().GetField(name,All).GetValue(obj);
    static void Check(bool ok,string message){ if (!ok) throw new Exception(message); }
#if PLAYER
    [STAThread] static void Main()
    {
        var asm = Assembly.LoadFrom("release/nativePC/HuntMusicMod/HuntMusicPlayer.dll");
        var panel = asm.GetType("PanelMusic",true);
        var site = FormatterServices.GetUninitializedObject(asm.GetType("MusicSite",true));
        Call(site,"AspectRatio13");
        using var bus = (IDisposable)Get(site,"bus");
        var mem = (MemoryMappedViewAccessor)Get(bus,"mem");
        foreach (var c in Cases)
        {
            var client = new Rectangle(0,0,c[0],c[1]);
            mem.Write(1948,c[2]/9f);
            mem.Write(0,Stopwatch.GetTimestamp());
            var ratio = (float)Call(site,"AspectRatio13");
            var size = (Size)Call(panel,"PanelSize28",client,ratio);
            Check(size == new Size(c[3],c[4]),"panel "+client+" mode "+c[2]+" got "+size);
            var hud = (int[])Call(site,"HudView13",client);
            Check(hud[0]==c[5] && hud[1]==c[6],"HUD preview "+client);
            mem.Write(0,0L);
            mem.Write(1948,0f);
            Check((float)Call(site,"AspectRatio13")==ratio,"keep last layout through a quest transition");
        }
        foreach (float invalid in new[]{0f,float.NaN,float.PositiveInfinity,1f})
        {
            Size Window(int w,int h)=>(Size)Call(panel,"PanelSize28",new Rectangle(0,0,w,h),invalid);
            Check(Window(3440,1440)==new Size(2520,1080) && Window(1920,1080)==new Size(1616,909),"window fallback");
        }
        Console.WriteLine($"PASS {Cases.Length} panel sizes, HUD previews, stale heartbeat and standalone window fallback");
    }
#else
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,All).SetValue(obj,value);
    static unsafe void Main()
    {
        var asm=Assembly.LoadFrom("release/nativePC/plugins/CSharp/HuntMusicWorld.dll");
        var aspect=asm.GetType("WorldAspect13",true);
        var world=asm.GetType("HuntMusic.WorldLyrics",true);
        float Parse(params string[] lines)=>(float)Call(aspect,"Preference",(object)lines);
        const string section="[GraphicsOption]";
        Check(Parse(section," Aspect Ratio = On ")==21f/9 && Parse(section,"Aspect Ratio=Off")==16f/9,"game settings");
        Check(Parse(section,"Ultrawide Mode UI Layout=1",";Aspect Ratio=On","[Other]","Aspect Ratio=On")==0,"unrelated settings");
        Check(Parse(section,"Aspect Ratio=Offensive")==0 && Parse(section,"Aspect Ratio=21:9")==21f/9,"exact values");
        using var screen=(IDisposable)Activator.CreateInstance(asm.GetType("HuntMusic.Screen22",true),true);
        using var hud=(IDisposable)Activator.CreateInstance(asm.GetType("WorldHud",true),true);
        using var bus=(IDisposable)Activator.CreateInstance(asm.GetType("HudBus",true),true);
        var frame=Activator.CreateInstance(asm.GetType("HudBus+Frame",true),true);
        var mem=(MemoryMappedViewAccessor)Get(Get(screen,"bus"),"mem");
        Set(frame,"id",1);Set(frame,"state",4);Set(frame,"cover","");Set(frame,"title","Test");
        Set(frame,"artist","Artist");Set(frame,"source","Mock");Set(frame,"next","Next");
        Set(frame,"fields",127);Set(frame,"scale",175);
        Set(screen,"id",1);Set(screen,"current",new TextureHandle(51));
        var ctx=ImGui.CreateContext();
        try
        {
            var io=ImGui.GetIO();
            io.NativePtr->IniFilename=null;
            io.Fonts.AddFontDefault();
            Check(io.Fonts.Build(),"font setup");
            int frames=0;
            foreach (var c in Cases)
            {
                var full=new Vector2(c[0],c[1]);
                var proj=Matrix4x4.CreatePerspectiveFieldOfView(.94f,c[2]/9f,1,50000);
                Call(aspect,"Observe",proj);
                Call(aspect,"Observe",default(Matrix4x4));
                var size=(Vector2)Call(world,"Viewport31",full,proj);
                Check(Vector2.Distance(size,new Vector2(c[5],c[6]))<.51f,"camera fit "+size);
                var corner=(full-size)*.5f;
                io.DisplaySize=full;
                Set(screen,"width",(uint)c[3]);Set(screen,"height",(uint)c[4]);
                mem.Write(16,1);mem.Write(32,c[0]);mem.Write(36,c[1]);mem.Write(40,100);
                mem.Write(8,Stopwatch.GetTimestamp());mem.Write(20,0);
                ImGui.NewFrame();
                Call(screen,"Draw");
                Check(mem.ReadInt32(20)==1 && Math.Abs(mem.ReadSingle(1948)-c[2]/9f)<.0001f,"overlay handshake and ratio");
                var verts=ImGui.GetBackgroundDrawList().VtxBuffer;
                Vector2 lo=full,hi=Vector2.Zero;
                for(int i=0;i<verts.Size;i++){lo=Vector2.Min(lo,verts[i].pos);hi=Vector2.Max(hi,verts[i].pos);}
                // Compare the real rounded image bounds with the WinForms client origin at every corner.
                var start=new Vector2((c[0]-c[3])/2,(c[1]-c[4])/2);
                var end=start+new Vector2(c[3],c[4]);
                Check(verts.Size>0 && Vector2.Distance(lo,start)<2 && Vector2.Distance(hi,end)<2,"panel "+lo+".."+hi+" vs "+start+".."+end);
                ImGui.EndFrame();
                foreach(int x in new[]{0,9999}) foreach(int y in new[]{0,9999})
                {
                    Set(frame,"x",x);Set(frame,"y",y);
                    Call(bus,"Write",frame);
                    ImGui.NewFrame();
                    Call(hud,"Draw",false);
                    verts=ImGui.GetBackgroundDrawList().VtxBuffer;
                    Check(verts.Size>0,"HUD visible");
                    for(int i=0;i<verts.Size;i++)
                    {
                        var p=verts[i].pos;
                        Check(p.X>=corner.X-1 && p.Y>=corner.Y-1 && p.X<=full.X-corner.X+1 && p.Y<=full.Y-corner.Y+1,"HUD "+p+" outside "+size);
                    }
                    ImGui.EndFrame();
                }
                var type=asm.GetType("LineAnchor",true);
                var anchor=Activator.CreateInstance(type);
                var facing=-Vector3.UnitZ;
                long tick=Stopwatch.GetTimestamp();
                for(int j=0;j<90;j++)
                {
                    float a=j*MathF.PI/45;
                    var view=Matrix4x4.CreateLookAt(new Vector3(450*MathF.Sin(a),180,450*MathF.Cos(a)),new Vector3(0,130,0),Vector3.UnitY);
                    Check((bool)Call(anchor,"Update37",1+j/15,Vector3.Zero,facing,view,proj,size,22f,default(Vector4),true,tick+=Stopwatch.Frequency/90),"lyric placement");
                    var plane=Activator.CreateInstance(type.GetNestedType("Plane"),new object[]{anchor,view*proj,size,corner,22f});
                    Check((bool)Call(plane,"Fits",22f,true),"projected line");
                    frames++;
                }
            }
            Console.WriteLine($"PASS {Cases.Length} game layouts, ImGui mirror alignment, four HUD corners, {frames} lyric frames and exact INI keys");
        }
        finally { ImGui.DestroyContext(ctx); }
    }
#endif
}
