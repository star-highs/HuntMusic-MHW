using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;

class TestHud {
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static object Call(object o,string method,params object[] args)=>
        (o as Type??o.GetType()).GetMethod(method,All).Invoke(o is Type?null:o,args);
    static void Check(bool value,string name){if(!value)throw new Exception(name);}

    static void Covers(Type hud){
        Uri[] urls(string s)=>(Uri[])Call(hud,"CoverUrls",s);
        foreach(string host in new[]{"i0.hdslb.com","i2.biliimg.com"}){
            string raw="https://"+host+"/bfs/archive/0123456789.jpg";
            foreach(string suffix in new[]{"","@160w_160h_1c.webp","@96w_96h_1c.jpg","@640w_400h.webp@160w_160h_1c.webp?x=1"}){
                var candidates=urls(raw+suffix);
                Check(candidates.Length==2&&candidates[0].AbsoluteUri==raw+"@96w_96h_1c.jpg"&&
                    candidates[1].AbsoluteUri==raw,"Bilibili thumbnail and original fallback");
            }
        }
        foreach(string bad in new[]{"http://i0.hdslb.com","https://i0.hdslb.com.evil.invalid",
                "https://x@i0.hdslb.com","https://i0.hdslb.com:8081","file:///C:/tmp","https://127.0.0.1"}){
            Check(urls(bad+"/bfs/archive/abc.jpg").Length==0,"unsafe cover");
        }
        Check(urls("https://p1.music.126.net/image.jpg?param=80y80")[0].Query=="?param=96y96","cloud size");
        Check(urls("https://y.gtimg.cn/cover.jpg").Length==1,"QQ cover");
        var file=Path.GetFullPath("testprefs/hud/square.png");
        string png;
        using(var src=new Bitmap(192,96)){
            using(var g=Graphics.FromImage(src)){
                g.Clear(Color.Red);g.FillRectangle(Brushes.Lime,48,0,96,96);
            }
            Call(hud,"SaveSquare",src,file);
        }
        using(var square=new Bitmap(file)){
            Check(square.RawFormat.Guid==ImageFormat.Png.Guid&&square.Size==new Size(96,96)&&
                square.GetPixel(4,48).G>240&&square.GetPixel(91,48).G>240,"square crop, no stretching");
        }
        png=Convert.ToBase64String(File.ReadAllBytes(file));
        using(var h=(IDisposable)Activator.CreateInstance(hud)){
            string cover()=>(string)hud.GetField("path",All).GetValue(h);
            void frame(int seq,int fields)=>Call(h,"Publish","{\"seq\":"+seq+",\"state\":1,\"fields\":"+fields+",\"art\":\"client7:1\"}");
            Call(h,"SetCover",png);
            frame(1,127);
            Check(SpinWait.SpinUntil(()=>File.Exists(cover()),2000),"local cover ready");
            string prepared=cover();
            frame(2,127);
            Check(cover()==prepared&&File.Exists(prepared),"same artwork reused across episodes");
            frame(3,2);
            Check(cover()==""&&!File.Exists(prepared),"old cover cleared when art hidden");
            Call(h,"Load",1,"client7:1",png);
            Check(cover()=="","stale cover cannot reappear");
        }
        Console.WriteLine("PASS Bilibili JPEG candidates, allowed CDNs, 96px crop, reuse and stale covers");
    }

    static void Main(){
        var asm=Assembly.LoadFrom(@"release\nativePC\HuntMusicMod\HuntMusicPlayer.dll");
        var keys=Activator.CreateInstance(asm.GetType("ControlKeys"));
        bool press(bool enabled,bool pressed)=>(bool)Call(keys,"HudToggle",enabled,pressed);
        Check(!press(false,true)&&!press(true,true)&&!press(true,false),"inactive press or held on focus");
        Check(press(true,true)&&!press(true,true)&&!press(false,true)&&!press(true,true),"long press repeats");
        keys.GetType().GetField("Desktop",All).SetValue(keys,true);
        Check(!press(true,false)&&press(true,true),"desktop hotkey");
        Console.WriteLine("PASS HUD shortcut edge, focus and desktop mode");

        var path=Path.GetFullPath("testprefs/hud");
        Directory.CreateDirectory(path);
        asm.GetType("Paths16").GetField("current",All).SetValue(null,path);
        var hud=asm.GetType("PlayerHud");
        string settings()=>(string)Call(hud,"Settings");
        var file=Path.Combine(path,"hud5.txt");
        File.WriteAllText(file,"0,220,190,125");
        Check(settings()=="0,220,190,125","AR3 settings");
        File.WriteAllText(file,"0,111,219,125");
        Check(settings()=="0,97,646,125","migrate original AR3 position only");
        File.WriteAllText(file,"1,111,219,115,1,135,65");
        Check(settings()=="1,97,646,115,1,135,65","migrate prior position, preserve details and lyrics");
        File.WriteAllText(file,"1,111,220,115,1,135,65");
        Check(settings()=="1,111,220,115,1,135,65","manual position unchanged");
        const string data="1,2051,926,175,1,160,0";
        Call(hud,"Save",data);Check(settings()==data,"seven-field settings");
        Call(hud,"Save",data+"'");Check(settings()==data,"bad preference ignored");
        const string explicitPos="1,111,219,115,1,135,65,69";
        Call(hud,"Save",explicitPos);Check(settings()==explicitPos,"new deliberate position unchanged");
        for(int mask=1;mask<=127;mask++){
            string pref=data+","+mask;
            Call(hud,"Save",pref);Check(settings()==pref,"visibility mask "+mask);
        }
        foreach(var bad in new[]{"0","128","-1","127,1","7\n","2'"}){
            Call(hud,"Save",data+","+bad);Check(settings()==data+",127","bad mask ignored");
        }
        File.WriteAllText(file,data+"\n");Check(settings()=="1,97,646,100","invalid settings fallback");
        Console.WriteLine("PASS HUD preference migration, persistence and malformed input");
        Covers(hud);

        using(var publisher=(IDisposable)Activator.CreateInstance(hud))
        using(var bus=(IDisposable)Activator.CreateInstance(asm.GetType("HudBus"),true)){
            object read()=>Call(bus,"Read",Stopwatch.GetTimestamp());
            float value(string property)=>(float)bus.GetType().GetProperty(property,All).GetValue(bus);
            Call(publisher,"Publish","{\"state\":1,\"details\":1,\"lyricSize\":125,\"lyricOpacity\":37}");
            var f=read();
            object field(string name)=>f.GetType().GetField(name,All).GetValue(f);
            Check((int)f.GetType().GetField("details",All).GetValue(f)==1,"details");
            Check((int)field("fields")==127&&(string)field("next")=="","legacy fields");
            Check(value("LyricScale")==1.25f&&value("LyricOpacity")==.37f,"active HUD");
            void send(int mask,string next){
                Call(publisher,"Publish","{\"state\":1,\"fields\":"+mask+",\"source\":\"网易云 · 内置\",\"next\":\""+next+"\"}");
                f=read();
                Check((string)field("source")=="网易云 · 内置"&&(string)field("cover")=="","adjacent fields intact");
            }
            string full=new string('歌',200);
            send(64,full);
            Check((int)field("fields")==64&&(string)field("next")==full,"600-byte next track");
            string longName=new string('风',199);
            send(127,longName+"🌙");
            Check((string)field("next")==longName,"intact surrogate at UTF-16 limit");
            send(2,"隐藏的下一首");
            Check((int)field("fields")==2&&(string)field("next")=="","disabled next cleared");
            send(0,"下一首");
            Check((int)field("fields")==127&&(string)field("next")=="下一首","fallback mask");
            send(127,"");
            Check((string)field("next")=="","empty queue cleared");
            Call(publisher,"Publish","{\"state\":1,\"predicted\":true,\"next\":\"候选曲目\"}");
            f=read();Check((bool)field("predicted")&&(string)field("next")=="候选曲目","desktop forecast label");
            send(127,"队列曲目");Check(!(bool)field("predicted"),"forecast label cleared");
            Console.WriteLine("PASS HUD fields, Unicode next track, hidden and missing next track");
            Call(publisher,"Publish","{\"state\":0,\"lyricSize\":160,\"lyricOpacity\":0}");
            Check(read()==null&&value("LyricScale")==1.6f&&value("LyricOpacity")==0,"hidden HUD");
            Call(publisher,"Publish","{\"state\":0}");
            Check(read()==null&&value("LyricScale")==1f&&value("LyricOpacity")==1f,"legacy packet");
            Console.WriteLine("PASS HUD details, lyric settings while hidden and legacy packet");
        }
    }
}
