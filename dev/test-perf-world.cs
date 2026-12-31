// Exercise the real memory maps and ImGui draw lists. Synthetic texture
// handles are all discarded by RendererReset, never sent to a GPU or unloaded.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Numerics;
using System.Reflection;
using System.Threading;
using ImGuiNET;
using SharpPluginLoader.Core.Rendering;

class PerfWorldTest {
    const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    static object Field(object o,string name)=>o.GetType().GetField(name,All).GetValue(o);
    static void Set(object o,string name,object v)=>o.GetType().GetField(name,All).SetValue(o,v);
    static object Invoke(object o,string name,params object[] args)=>(o as Type??o.GetType()).GetMethod(name,All).Invoke(o is Type?null:o,args);
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
    static unsafe void Prior(string file){
        var asm=Assembly.LoadFrom(file);
        var ctx=ImGui.CreateContext();
        try{
            var io=ImGui.GetIO();io.NativePtr->IniFilename=null;
            io.Fonts.AddFontDefault();Check(io.Fonts.Build(),"font build");io.DisplaySize=new Vector2(1920,1080);
            using var hud=(IDisposable)Activator.CreateInstance(asm.GetType("WorldHud",true),true);
            using var bus=(IDisposable)Activator.CreateInstance(asm.GetType("HudBus",true),true);
            try{
                var f=Activator.CreateInstance(asm.GetType("HudBus+Frame",true),true);
                Set(f,"state",1);Set(f,"scale",100);Set(f,"details",0);Set(f,"fields",127);
                Set(f,"cover","same");Set(f,"title","test");Set(f,"artist","artist");
                for(int i=1;i<=20;i++){
                    Set(f,"id",i);Invoke(bus,"Write",f);
                    Set(hud,"tex",new TextureHandle(54));Set(hud,"loaded","same");
                    ImGui.NewFrame();Invoke(hud,"Draw",false);
                    Check(ImGui.GetBackgroundDrawList().VtxBuffer.Size>0,"HUD drawn");
                    Check((TextureHandle)Field(hud,"tex")==TextureHandle.Invalid,"baseline stale");
                    Check((int)Invoke(Field(hud,"retired"),"get_Count")==1,"baseline retirement");
                    // Do not let a fake native texture handle reach Dispose().
                    Invoke(Field(hud,"retired"),"Clear");
                    ImGui.EndFrame();
                }
                Console.WriteLine("PASS v1.4.0 retired the same valid cover on 20/20 track changes");
            }finally{Invoke(hud,"RendererReset");}
        }finally{ImGui.DestroyContext(ctx);}
    }
    static unsafe void Main(string[] args){
        if(args.Length==1){Prior(args[0]);return;}
        var asm=Assembly.LoadFrom("release/nativePC/plugins/CSharp/HuntMusicWorld.dll");
        var perf=asm.GetType("Perf141",true);
        string root=Path.GetFullPath("testprefs/perf-"+Guid.NewGuid().ToString("N"));
        string marker=Path.Combine(root,"nativePC/HuntMusicMod/quest-diagnostics.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(marker));
        var trace=asm.GetType("QuestTrace",true);
        foreach(var mode in new[]{"trace-only","off","no-screen","no-hud","no-lyrics","no-sample","perf-typo",""}){
            File.WriteAllText(marker,mode);
            Invoke(perf,"Open",root,root,"world");
            Check(!(bool)Invoke(perf,"get_Enabled"),"unexpected perf capture "+mode);
        }
        Check(!Directory.Exists(Path.Combine(root,"HuntMusic")),"default diagnostics should not start sampler");
        foreach(var part in new[]{"Screen","Hud","Lyrics","Sample"}){
            File.WriteAllText(marker,"perf-no-"+part.ToLowerInvariant());
            var tr=Activator.CreateInstance(trace,All,null,new object[]{root,root},null);
            foreach(var skip in new[]{"Screen","Hud","Lyrics","Sample"})
                Check((bool)Invoke(tr,"get_Skip"+skip)==(skip==part),"unexpected skip "+part+" / "+skip);
        }
        File.WriteAllText(marker,"perf");
        Invoke(perf,"Open",root,root,"world");Check((bool)Invoke(perf,"get_Enabled"),"trace enabled");
        var ctx=ImGui.CreateContext();
        try{
            var io=ImGui.GetIO();io.NativePtr->IniFilename=null;
            io.Fonts.AddFontDefault();Check(io.Fonts.Build(),"font build");io.DisplaySize=new Vector2(1920,1080);
            using var screen=(IDisposable)Activator.CreateInstance(asm.GetType("HuntMusic.Screen22",true),true);
            using var hud=(IDisposable)Activator.CreateInstance(asm.GetType("WorldHud",true),true);
            using var bus=(IDisposable)Activator.CreateInstance(asm.GetType("HudBus",true),true);
            try{
                var mem=(MemoryMappedViewAccessor)Field(Field(screen,"bus"),"mem");
                Set(screen,"id",71);Set(screen,"width",1616U);Set(screen,"height",909U);
                Set(screen,"current",new TextureHandle(32));
                mem.Write(16,71);mem.Write(32,1920);mem.Write(36,1080);
                mem.Write(40,90);mem.Write(2000,1001);mem.Write(2032,1);
                float[] rails={1616,909,90,825,600,1250,828,180,.41f,.01f,.84f};
                void Draw(int version,bool stale,bool valid){
                    mem.Write(1952,version);mem.WriteArray(1956,rails,0,rails.Length);
                    long t=Stopwatch.GetTimestamp();mem.Write(8,t);mem.Write(2040,stale?t-Stopwatch.Frequency:t);
                    ImGui.NewFrame();Invoke(screen,"Draw");
                    Check(mem.ReadInt32(20)==71&&ImGui.GetBackgroundDrawList().VtxBuffer.Size>0,"ack and geometry");
                    Check(mem.ReadInt32(2004)==(valid?71:0),"native rails gate");
                    Check(mem.ReadInt32(2000)==1001&&mem.ReadInt64(2008)==0&&mem.ReadInt32(2032)==1,"adjacent fields");
                    ImGui.EndFrame();
                }
                Draw(2,false,true);Draw(3,false,false);Draw(4,true,false);Draw(0,false,false);
                rails[4]=0;Draw(6,false,false);rails[4]=600;Draw(8,false,true);
                Invoke(screen,"RendererReset");Check(mem.ReadInt32(2004)==0,"rails reset");

                var f=Activator.CreateInstance(asm.GetType("HudBus+Frame",true),true);
                Set(f,"state",1);Set(f,"scale",100);Set(f,"details",0);Set(f,"fields",127);
                Set(f,"cover","same");Set(f,"title","test");Set(f,"artist","artist");
                Set(hud,"tex",new TextureHandle(54));Set(hud,"loaded","same");
                for(int i=1;i<=20;i++){
                    Set(f,"id",i);Invoke(bus,"Write",f);
                    for(int collapsed=0;collapsed<2;collapsed++){
                        if(collapsed==1)Set(hud,"opened",Stopwatch.GetTimestamp()-5*Stopwatch.Frequency);
                        ImGui.NewFrame();Invoke(hud,"Draw",false);
                        Check(ImGui.GetBackgroundDrawList().VtxBuffer.Size>0,"HUD drawn");
                        Check((TextureHandle)Field(hud,"tex")!=TextureHandle.Invalid,"same cover dropped");
                        Check((int)Invoke(Field(hud,"retired"),"get_Count")==0,"redundant retirement");
                        ImGui.EndFrame();
                    }
                }
                Set(f,"cover","");Invoke(bus,"Write",f);
                ImGui.NewFrame();Invoke(hud,"Draw",false);ImGui.EndFrame();
                Check((TextureHandle)Field(hud,"tex")==TextureHandle.Invalid&&(int)Invoke(Field(hud,"retired"),"get_Count")==1,"remove old cover");
                Console.WriteLine("PASS native slider acknowledgment, stale/fallback paths, 20 shared cover changes and collapse");
            }finally{Invoke(screen,"RendererReset");Invoke(hud,"RendererReset");}
        }finally{ImGui.DestroyContext(ctx);}
        var mark=(Action<string,long,int,long>)perf.GetMethod("Mark",All).CreateDelegate(typeof(Action<string,long,int,long>));
        for(int i=0;i<500;i++)mark("render",Stopwatch.GetTimestamp(),3,i);
        Invoke(perf,"Stop");
        string[] files=Array.Empty<string>();string[] rows=Array.Empty<string>();
        for(int retry=0;retry<125;retry++){
            Thread.Sleep(20);
            files=Directory.GetFiles(root,"world0.csv",SearchOption.AllDirectories);
            if(files.Length==1){
                using var input=new FileStream(files[0],FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
                using var text=new StreamReader(input);
                rows=text.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries);
                if(rows.Length>=502)break;
            }
        }
        Check(rows.Length>=502&&rows[0].Trim()=="ticks,event,duration,number,value"&&rows[1].Contains(",frequency,"),"trace header and buffer");
        foreach(var row in rows)Check(!row.Contains("same")&&!row.Contains("artist")&&!row.Contains(root),"private value leaked");
        Check(!(bool)Invoke(perf,"get_Enabled"),"trace stopped");
        Console.WriteLine("PASS trace disabled by default, opt-in, filters, bounded buffer and shutdown flush");
    }
}
