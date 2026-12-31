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
    static unsafe int RangeThemes(Assembly asm,object bus,object hudFrame,Matrix4x4 projection,Vector2 full,Vector2 corner)
    {
        var world=asm.GetType("HuntMusic.WorldLyrics",true);
        var host=Activator.CreateInstance(world);
        using var hud=(IDisposable)Get(host,"hud5");
        var frameType=world.GetNestedType("Frame",BindingFlags.NonPublic);
        var verseType=asm.GetType("VerseChannel+Verse",true);
        int key=1000,total=0;
        const string text="This line tests timed words across a long page";
        var beats=new ushort[text.Length];
        for(int i=0;i<beats.Length;i++)beats[i]=(ushort)(80*i);
        foreach(int scale in new[]{60,100,160})
        {
            Set(hudFrame,"state",0);
            Set(hudFrame,"lyricSize",scale);
            Set(hudFrame,"lyricOpacity",100);
            Call(bus,"Write",hudFrame);
            ImGui.NewFrame();
            Call(hud,"Draw",false);
            Check(Math.Abs((float)Call(hud,"get_LyricScale")-scale/100f)<.001f && (Vector4)Call(hud,"get_Bounds")==default,"hidden HUD keeps lyric size only");
            ImGui.EndFrame();
            for(int style=1;style<=8;style++)
            {
                var line=Activator.CreateInstance(verseType);
                Set(line,"key",++key);Set(line,"prior",0);Set(line,"play",true);
                Set(line,"smooth",true);Set(line,"range",true);Set(line,"nextAt",4900);
                Set(line,"text",text);Set(line,"next","Next phrase");
                Set(line,"duration",5400L);Set(line,"fade",4620);Set(line,"voice",4200);Set(line,"beats",beats);
                Set(line,"classic",style==2);Set(line,"ink",style==3);Set(line,"accent",Math.Max(0,style-3));
                long now=Stopwatch.GetTimestamp();
                Call(host,"SelectLayer39",line,now);
                var layer=Get(host,"now26");
                var anchor=Get(layer,"anchor");
                Vector3 initial=default,hunter=default;
                object starts=null,glyphs=null,pages=null;
                foreach(int ms in new[]{900,1100,1190,1290,1550,3200})
                {
                    long stamp=now+ms*Stopwatch.Frequency/1000;
                    Set(line,"ticks",stamp);Set(line,"elapsed",(long)ms);
                    Set(layer,"line",line);
                    if(ms==1100)hunter=new Vector3(initial.X,0,initial.Z+740);
                    var view=Matrix4x4.CreateLookAt(hunter+new Vector3(0,175,450),hunter+new Vector3(0,130,0),Vector3.UnitY);
                    // The body faces the opposite direction from the camera.
                    var frame=Activator.CreateInstance(frameType,new object[]{0,line,Vector3.Zero,Vector3.UnitZ,hunter,view,projection});
                    ImGui.NewFrame();
                    Call(layer,"Draw",frame,stamp,default(Vector4));
                    var verts=ImGui.GetBackgroundDrawList().VtxBuffer;
                    if(ms!=1290)Check(verts.Size>0,"range theme invisible "+style+" "+scale+" "+ms);
                    for(int i=0;i<verts.Size;i++){
                        var pos=verts[i].pos;
                        Check(pos.X>=corner.X-1&&pos.X<=full.X-corner.X+1&&pos.Y>=corner.Y-1&&pos.Y<=full.Y-corner.Y+1,
                            "range theme outside active display "+style+" "+scale+" "+ms+" "+pos);
                    }
                    var point=(Vector3)Get(anchor,"Point");
                    if(ms==900){
                        initial=point;
                        Check(initial.Z<0,"camera, not the hunter, sets the forward axis");
                        starts=Get(layer,"starts");glyphs=Get(layer,"glyphs");pages=Get(layer,"pages");
                    }else{
                        Check((point==initial)==(ms<1290),"exactly one mid-line move");
                        Check(starts==Get(layer,"starts")&&glyphs==Get(layer,"glyphs")&&pages==Get(layer,"pages"),"move must not rebuild the text");
                    }
                    Check((double)Get(layer,"elapsed25")==ms,"timing continues through relocation");
                    ImGui.EndFrame();
                    total++;
                }
            }
        }
        return total;
    }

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
            int frames=0,rangeFrames=0;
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
                    Set(frame,"state",4);
                    Set(frame,"x",x);Set(frame,"y",y);
                    Call(bus,"Write",frame);
                    ImGui.NewFrame();
                    Call(hud,"Draw",false);
                    verts=ImGui.GetBackgroundDrawList().VtxBuffer;
                    Check(verts.Size>0,"HUD visible");
                    var rect=(Vector4)Call(hud,"get_Bounds");
                    Check(rect.X>=-.001f&&rect.Y>=-.001f&&rect.Z>rect.X&&rect.W>rect.Y&&rect.Z<=1.001f&&rect.W<=1.001f,"HUD exclusion area");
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
                rangeFrames+=RangeThemes(asm,bus,frame,proj,full,corner);
            }
            Console.WriteLine($"PASS {Cases.Length} game layouts, ImGui mirror alignment, four HUD corners, {frames} lyric frames and exact INI keys");
            Console.WriteLine($"PASS {rangeFrames} ImGui range frames, all 8 themes, 60/100/160%, continuous word clock and reused glyphs");
        }
        finally { ImGui.DestroyContext(ctx); }
    }
#endif
}
