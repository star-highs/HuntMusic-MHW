// Supplementary offline microbenchmarks and race/fallback checks.
// Measure bounded GDI+ work on the published assemblies; no audio device,
// network request, actual cover, song, game or font registration is involved.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

partial class SwitchWebView {
    static volatile bool barsAck=true;
    static volatile bool overlayGuard;
    static volatile int overlayRead,overlayFirst;
    static void AssetBench(string folder,int count){
        Environment.SetEnvironmentVariable("TEMP",folder);
        Environment.SetEnvironmentVariable("TMP",folder);
        object Field(object o,string key)=>o.GetType().GetField(key,All).GetValue(o);
        var sets=new List<object>();
        void Bench(string name,int n,Action<int> run,Func<long> size=null){
            for(int i=0;i<2;i++)run(i);
            var samples=new List<double>();
            long bytes=0;
            for(int i=0;i<n;i++){
                long t=Now();run(i+2);samples.Add(Ms(Now()-t));
                if(size!=null)bytes+=size();
            }
            sets.Add(new {name,samples,bytes});
            Console.WriteLine("PASS {0}, {1} samples, {2} bytes",name,n,bytes);
        }
        string png;
        using(var bitmap=new Bitmap(96,96))
        using(var stream=new MemoryStream()){
            using(var g=Graphics.FromImage(bitmap)){
                g.Clear(Color.Navy);g.FillEllipse(Brushes.Goldenrod,10,12,68,69);
            }
            bitmap.Save(stream,ImageFormat.Png);
            png=Convert.ToBase64String(stream.ToArray());
        }
        var h=asm.GetType("PlayerHud",true);
        var load=h.GetMethod("Load",All);
        var publish=h.GetMethod("Publish",All);
        var art="client7:001";
        using(var hud=(IDisposable)Activator.CreateInstance(h,true)){
            Set(hud,"art",art);
            Set(hud,"revision",1);
            string file="";
            void Decode(int i){
                if(file!="")File.Delete(file);
                load.Invoke(hud,new object[]{1,art,png});
                file=(string)Field(hud,"path");
                if(!File.Exists(file)||Path.GetDirectoryName(file)!=folder)throw new Exception("isolated cover");
            }
            Bench("cover-new",count,Decode,()=>new FileInfo(file).Length);
            int revision=(int)Field(hud,"revision");
            Bench("cover-reuse",count,i=>{
                publish.Invoke(hud,new object[]{"{\"art\":\"client7:001\",\"state\":1,\"fields\":127,\"scale\":100,\"seq\":"+i+"}"});
                if(revision!=(int)Field(hud,"revision")||file!=(string)Field(hud,"path"))throw new Exception("reloaded cover");
            });
        }

        var glyph=asm.GetType("Fonts30",true);
        var verse=asm.GetType("VerseChannel",true);
        var letters=verse.GetMethod("Letters",All);
        var fonts=Activator.CreateInstance(glyph,new object[]{folder,(Action<string>)(_=>{})});
        string first="ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        string second="0123456789abcdefghijklmnop";
        var update=glyph.GetMethod("Update",All);
        Bench("font-default",count,i=>update.Invoke(fonts,new object[]{null,first,second}));
        if((int)Field(fonts,"id")!=0||(string)Field(fonts,"path")!="")throw new Exception("default font rasterized");
        var render=glyph.GetMethod("Render",All);
        var path=Path.Combine(folder,"fixture.png");
        try{
            Bench("font-custom",count,i=>{
                if(File.Exists(path))File.Delete(path);
                var chars=letters.Invoke(null,new object[]{first,second});
                render.Invoke(null,new object[]{path,chars,"Segoe UI"});
            },()=>new FileInfo(path).Length);
        }finally{if(File.Exists(path))File.Delete(path);}

        // One 20 ms block of synthetic bounded stereo samples at 48 kHz.
        var audio=asm.GetType("RelayAudio13",true);
        var dsp=Activator.CreateInstance(audio,true);
        var process=(Action<float[],int,float,float,bool,bool>)audio.GetMethod("Process",All).CreateDelegate(
            typeof(Action<float[],int,float,float,bool,bool>),dsp);
        var pack=(Func<float[],short[],int,int,bool>)audio.GetMethod("Pack",All).CreateDelegate(
            typeof(Func<float[],short[],int,int,bool>));
        float[] input=new float[1920],buffer=new float[1920];
        short[] pcm=new short[1920];
        for(int i=0;i<input.Length;i++)input[i]=i%4<2?.001f:-.001f;
        Bench("relay-process-pack",count*100,i=>{
            Array.Copy(input,buffer,input.Length);
            process(buffer,buffer.Length,100f,.68f,i%100==0,false);
            if(!pack(buffer,pcm,buffer.Length,0))throw new Exception("no signal");
        });
        var info=new{sha256=playerHash,version=FileVersionInfo.GetVersionInfo("HuntMusicPlayer.dll").ProductVersion,assets=sets};
        File.WriteAllText("result.json",json.Serialize(info),new UTF8Encoding(false));
    }

    static async Task Guards(int count){
        if(await Js("typeof panel141")!="\"number\"")throw new Exception("Candidate guard test requires v1.4.1");
        await Next("qaPlay()");
        await WaitFor("panel141===2");
        await Js(@"window.qaSwatch=document.createElement('div');
           qaSwatch.style.cssText='position:fixed;top:4px;left:4px;width:68px;height:68px;z-index:2147483647;pointer-events:none;transition:none';
           document.body.appendChild(qaSwatch)");
        overlayGuard=true;
        for(int i=0;i<count;i++){
            await WaitFor("panel141===2&&frame141!==0");
            barsAck=false;
            await WaitFor("panel141===1");
            await Task.Delay(190);
            await Check("Math.abs($('seek').valueAsNumber/1000-engine.currentTime/engine.duration)<.004","JPEG-only fallback follows clock");
            barsAck=true;
            await WaitFor("panel141===2");
            Hide();await WaitFor("panel141===0&&frame141===0");
            await Next();
            await Check("panel141===0&&frame141===0&&!engine.paused","no hidden animation, advancing audio");
            await Js("qaSwatch.style.background='#fa1515'");
            overlayFirst=overlayRead=0;barsAck=i%2==0;
            await Open();
            await WaitFor("panel141==="+(barsAck?"2":"1")+"&&frame141!==0");
            await Until(()=>overlayRead==1);
            if(overlayFirst!=1)throw new Exception("first JPEG was stale");
            await Check("Math.abs($('seek').valueAsNumber/1000-engine.currentTime/engine.duration)<.013","reopen seek position");
            await Js("qaSwatch.style.background='#1754ef';redraw22()");
            await Until(()=>overlayRead==2);
            await Task.Delay(90);
            if(overlayRead!=2)throw new Exception("late frame replaced final content");
            barsAck=true;
        }
        overlayGuard=false;
        Console.WriteLine("PASS {0} reopened first and final JPEG states (native and fallback)",count);
        var qq=Call(host,"Service10","qq");
        await Tab("qq");warming=false;
        await Next("qaPlay()");Hide();await Task.Delay(420);
        for(int i=0;i<count;i++){
            int key=(int)Get(qq,"key");
            int next=(int.Parse(await Js("index"))+1)%4;
            string actual="0020mock10"+next;
            void Stage(string id)=>Call(host,"Command","qnext34:"+key+":"+id,(Action)(()=>{}));
            Stage("0020mock201");
            var previous=(Microsoft.Web.WebView2.WinForms.WebView2)Get(qq,"spare23");
            if(previous==null)throw new Exception("missing spare");
            cancelledSpares.Add(previous);
            Stage(actual);
            if(!previous.IsDisposed)throw new Exception("obsolete spare retained");
            if((string)Get(qq,"wanted141")!=actual||Get(qq,"spare23")!=null)throw new Exception("missing pending spare");
            int epoch=(int)Get(qq,"warmRun23");Stage(actual);
            if((int)Get(qq,"warmRun23")!=epoch)throw new Exception("duplicate target recreated");
            await Next();await Task.Delay(210);
            if((string)Get(qq,"mid")!=actual||Get(qq,"spare23")!=null||(string)Get(qq,"warmed23")!=""||
               (string)Get(qq,"wanted141")!=""||!(bool)Get(qq,"matched"))throw new Exception("obsolete QQ warm survived direct click");
        }
        Console.WriteLine("PASS {0} QQ direct plays during rapid warm replacement",count);
    }
}
