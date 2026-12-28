using System;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using ImGuiNET;

// Use the real World reader and ImGui command buffer. No GPU backend, game or artwork is needed.
class TestHudDraw
{
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static unsafe void Main()
    {
        var asm=Assembly.LoadFrom("release/nativePC/plugins/CSharp/HuntMusicWorld.dll");
        using var hud=(IDisposable)Activator.CreateInstance(asm.GetType("WorldHud",true),true);
        using var bus=(IDisposable)Activator.CreateInstance(asm.GetType("HudBus",true),true);
        var frame=Activator.CreateInstance(asm.GetType("HudBus+Frame",true),true);
        void Set(string name,object value)=>frame.GetType().GetField(name).SetValue(frame,value);
        var write=bus.GetType().GetMethod("Write",Private);
        var draw=(Action<bool>)hud.GetType().GetMethod("Draw",Private).CreateDelegate(typeof(Action<bool>),hud);
        var opened=hud.GetType().GetField("opened",Private);
        Set("id",1);Set("state",1);Set("cover","");Set("title",new string('T',160));
        Set("artist",new string('A',120));Set("source","网易云 · 内置");Set("at",169.0);Set("len",177.0);
        var ctx=ImGui.CreateContext();
        try
        {
            var io=ImGui.GetIO();
            io.NativePtr->IniFilename=null;
            io.Fonts.AddFontDefault();
            if(!io.Fonts.Build())throw new Exception("ImGui font build failed");
            // Draw suppresses exceptions in production so that a HUD problem never stops lyrics.
            bool inside=false;
            Exception failure=null;
            AppDomain.CurrentDomain.FirstChanceException+=(_,e)=>{if(inside)failure=e.Exception;};
            int count=0;
            void Check(Vector2 size,int scale,int pos,int details,string next,bool knownDuration=true)
            {
                io.DisplaySize=size;
                Set("scale",scale);Set("x",pos);Set("y",pos);Set("details",details);Set("next",next);
                Set("predicted",scale==175);
                Set("len",knownDuration?177.0:0.0);
                for(int fields=1;fields<=127;fields++)
                {
                    Set("fields",fields);
                    write.Invoke(bus,new[]{frame});
                    if(details==0)opened.SetValue(hud,Stopwatch.GetTimestamp()-5*Stopwatch.Frequency);
                    ImGui.NewFrame();
                    inside=true;
                    draw(false);
                    inside=false;
                    var vertices=ImGui.GetBackgroundDrawList().VtxBuffer;
                    string test=$"fields={fields}, details={details}, scale={scale}, position={pos}";
                    if(failure!=null)throw new Exception("HUD draw failed "+test,failure);
                    int available=31|(knownDuration?32:0)|(next.Length>0?64:0);
                    if((vertices.Size==0)!=((fields&available)==0))throw new Exception("HUD visibility "+test);
                    for(int i=0;i<vertices.Size;i++)
                    {
                        Vector2 p=vertices[i].pos;
                        // ImGui emits a one-pixel anti-aliasing fringe at the edges.
                        if(!(p.X>=-1 && p.Y>=-1 && p.X<=size.X+1 && p.Y<=size.Y+1))
                            throw new Exception($"out of view {p} {test}");
                    }
                    ImGui.EndFrame();
                    count++;
                }
            }
            var next=new string('N',200);
            foreach(int details in new[]{1,0})
            {
                Check(new Vector2(1920,1080),100,97,details,next);
                Check(new Vector2(3440,1440),175,9999,details,next);
                Check(new Vector2(2560,1440),175,0,details,"");
                Check(new Vector2(1280,720),60,9999,details,"");
                Check(new Vector2(1920,1080),100,9999,details,"",false);
            }
            Console.WriteLine($"PASS {count} HUD frames, 127 field selections, expanded and compact, with and without next track");
        }
        finally{ImGui.DestroyContext(ctx);}
    }
}
