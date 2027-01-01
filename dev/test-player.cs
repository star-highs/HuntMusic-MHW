using System;
using System.Collections;
using System.Reflection;
using System.IO;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
class TestPlayer{
 const BindingFlags All=BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
 static object Call(object o,string member,params object[] args) =>
     (o as Type??o.GetType()).GetMethod(member,All).Invoke(o is Type?null:o,args);
 static object Get(object o,string field)=> o.GetType().GetField(field,All).GetValue(o);
 static void Set(object o,string field,object value)=>o.GetType().GetField(field,All).SetValue(o,value);
 static Assembly lib=Assembly.LoadFrom(@"release\nativePC\HuntMusicMod\HuntMusicPlayer.dll");
 [STAThread]static void Main(){
    var path=Path.GetFullPath("testprefs");Directory.CreateDirectory(path);
    lib.GetType("Paths16").GetField("current",All).SetValue(null,path);
    var ini=Path.Combine(path,"Hotkeys.ini");
    if(File.Exists(ini))File.Delete(ini);
    object bindings()=>Activator.CreateInstance(lib.GetType("PlayerKeys"),true);
    var bind=bindings();
    bool show(bool focus,bool ready,bool visible=false)=>(bool)Call(bind,"ShouldOpen",focus,ready,visible);
    Check(!show(false,true)&&!show(true,false)&&!show(true,true,true)&&show(true,true)&&!show(true,true),"guide needs focus and active renderer, once only");
    string save(string s)=>(string)Call(bind,"Save",s);
    string custom="Ctrl+M|F3|F4|Shift+Up|Shift+Down";
    Check(save(custom)==""&&File.Exists(ini),"custom bindings saved");
    Check(save(custom.Replace("Ctrl+M","F8"))!=""&&save(custom.Replace("F3","Shift+F8"))!=""&&save(custom.Replace("F4","Ctrl+Alt+f8"))!="","game view mode keeps F8 and all F8 chords");
    bind=bindings();
    Check(!show(true,true)&&!((bool)Get(bind,"First"))&&((string[])Get(bind,"Labels"))[0]=="Ctrl+M","restart keeps choice");
    Check(save(custom.Replace("F4","F3"))!=""&&save(custom.Replace("F4","Ctrl+Alt+H"))!=""&&save(custom.Replace("F4","Alt+F4"))!=""&&save(custom.Replace("F3","0xFF"))!="","reject conflicts, reserved, illegal");
    var h=Activator.CreateInstance(lib.GetType("ControlKeys"));
    string poll(int v,int mask=0,long time=0,bool focus=true)=>Call(bind,"Poll",h,new Func<int,bool>(k=>k==v),focus,mask,time) as string;
    Check(poll(77,1)=="home"&&poll(77,1)==null&&poll(0)==null&&poll(77,0)==null,"custom menu key and exact modifiers");
    Set(bind,"Dialog",true);
    Check(poll(115)==null,"no skip while recording");
    Set(bind,"Dialog",false);
    Check(poll(115)==null&&poll(0)==null&&poll(115)=="next"&&poll(115)==null,"wait for release after recording");
    Check(poll(114,focus:false)==null&&poll(114)==null&&poll(0)==null&&poll(114)=="prev","no refocus activation");
    Check(poll(38,4)=="up"&&poll(38,4,319)==null&&poll(38,4,320)=="up","custom volume repeat");
    Set(h,"Desktop",true);
    Check(poll(40,4)==null&&poll(114)==null&&poll(77,1)=="home","custom keys respect desktop read-only mode");
    File.WriteAllText(ini,"Menu=WrongKey");
    bind=bindings();
    Check(show(true,true)&&((string[])Get(bind,"Labels"))[0]=="Home"&&save("Home|Ctrl+Alt+Left|Ctrl+Alt+Right|Ctrl+Alt+Up|Ctrl+Alt+Down")=="","recover malformed INI and save defaults");
    var keys=Activator.CreateInstance(lib.GetType("ControlKeys"));
    string key(long t,bool home=false,bool chord=false,bool left=false,bool right=false,bool up=false,bool down=false,bool f=true)=>
       Call(keys,"Step",f,home,chord,left,right,up,down,t) as string;
    Check(key(0,true)=="home" && key(16,true)==null && key(800,true)==null && key(810)==null && key(826,true)=="home","Home edge, no hold");
    Check(key(882,chord:true,left:true)=="prev" && key(990,chord:true,left:true)==null && key(1440,chord:true,left:true)==null && key(1500,chord:true,right:true)=="next","one skip per key");
    Check(key(1660,chord:true,up:true)=="up" && key(1750,chord:true,up:true)==null && key(1980,chord:true,up:true)=="up" && key(2010,chord:true,down:true)=="down" && key(2211,chord:true,down:true,f:false)==null,"volume repeat and focus");
    int shift(bool comma,bool period,bool chord=true)=>(int)Call(keys,"LyricStep",chord,comma,period);
    Check(shift(true,false)==0,"built-in ignores comma");
    Set(keys,"Desktop",true);
    Check(shift(true,false)==0&&shift(false,false)==0&&shift(true,false)==50&&shift(true,false)==0,"comma advances once after release");
    Check(shift(false,false)==0&&shift(false,true)==-50&&shift(false,true)==0,"period delays once");
    Check(shift(false,false)==0&&shift(true,true)==0&&shift(true,false)==0&&shift(false,false)==0&&shift(true,false,false)==0,"chord and simultaneous press guards");
    Check(key(2400,chord:true,right:true)==null&&key(2500,true,true,up:true)=="home"&&key(3000,chord:true,up:true)==null,"desktop disables mod arrows, Home retained");
    Set(keys,"Desktop",false);
    Check(key(3100,chord:true,up:true)==null&&key(3200)==null&&key(3300,chord:true,up:true)=="up","restore on release only");
    Type ms=lib.GetType("MusicSite");
    string meta="{\"id\":287794,\"br\":320000,\"code\":200,\"url\":\"http://m801.music.126.net/test.mp3\",\"time\":265573,\"freeTrialInfo\":null}";
    Uri source(string payload) =>(Uri)Call(ms,"ValidateSource37","287794",payload);
    Check(source(meta)?.Scheme=="https" && source(meta.Replace("320000","128000"))==null && source(meta.Replace("320000","0"))==null && source(meta.Replace("287794","287795"))==null && source(meta.Replace("null","{}"))==null && source(meta.Replace(".net/",".net.example/"))==null,"coop8 exact bitrate / id mismatch / trial / wrong domain");
    int quality142(string payload){
        object[] args={"287794",payload,0};
        var uri=(Uri)Call(ms,"ValidateSource142",args);
        if(uri==null)return 0;
        if(uri.Scheme!="https"||uri.Host!="m801.music.126.net")throw new Exception("cloud redirect");
        return (int)args[2];
    }
    var large143=meta.Replace("287794","3000000001.0").Replace("320000","320002");
    Uri accept143(string id,string raw)=>(Uri)Call(ms,"ValidateSource37",id,raw);
    Check(accept143("3000000001",large143)?.Scheme=="https" &&
          accept143("3000000001",large143.Replace("3000000001.0","3000000001"))!=null &&
          accept143("3000000001",large143.Replace(".0,", ".5,"))==null &&
          accept143("3000000002",large143)==null &&
          accept143("3000000001",large143.Replace("null","{}"))==null,
          "large WebView2 IDs accept exact decimal integers only, with full permission checks");
    Check(quality142(meta.Replace("320000","320001"))==320 &&
          quality142(meta.Replace("320000","319999"))==320 &&
          quality142(meta.Replace("320000","128002"))==128 &&
          quality142(meta.Replace("320000","321000"))==0 &&
          quality142(meta.Replace("320000","-1"))==0 &&
          quality142(meta.Replace("test.mp3","other.flac"))==0,
          "average bitrate tolerates encoding drift only around known MP3 rates");
    string standard142=meta.Replace("320000","128000");
    Check(new[]{128,192,256,320}.All(n=>quality142(meta.Replace("320000",(n*1000).ToString()))==n),
        "complete authorized MP3 responses retain actual bitrate");
    Check(quality142(standard142.Replace("null","{}"))==0 &&
          quality142(standard142.Replace("287794","287795"))==0 &&
          quality142(standard142.Replace("128000","123456"))==0 &&
          quality142(standard142.Replace("265573","0"))==0 &&
          quality142(standard142.Replace(":200,",":403,"))==0 &&
          quality142(standard142.Replace(".net/",".net.example/"))==0 &&
          quality142(standard142.Replace("m801","user@m801"))==0 &&
          quality142(standard142.Replace(".net/",".net:8080/"))==0 &&
          quality142(standard142.Replace("test.mp3","opaque"))==0 &&
          quality142(standard142.Replace("{","{\"type\":\"flac\","))==0 &&
          quality142(standard142.Replace("test.mp3","opaque").Replace("{","{\"encodeType\":\"mp3\","))==128,
        "trial, mismatched, untrusted and incompatible lower bitrate responses rejected");
    bool validPart(string header,long length,int start,int count) =>
        (bool)Call(ms,"ValidBlock143",header,length,start,count,0);
    Check(validPart("bytes 0-24575/123456",24576,0,24576) &&
          validPart("bytes 24576-28599/28600",4024,24576,24576) &&
          !validPart("bytes 0-24575/123456",24000,0,24576) &&
          !validPart("bytes 0-24575/123456",24576,100,24576) &&
          !validPart("bytes 0-24575/1200",24576,0,24576) &&
          !validPart("bytes 0-24575/*",24576,0,24576) &&
          !validPart("bytes 0-0/299999999",1,0,1) &&
          !validPart("bytes 0-999999/1000000",1000000,0,1000000),
          "cloud range boundaries, length, final block and memory cap");
    Type volume=lib.GetType("LevelBar");
    Call(volume,"Key","up");Call(volume,"Show",false,41);
    using(var level=MemoryMappedFile.OpenExisting("Local\\HuntMusic.Level."+Process.GetCurrentProcess().Id))
    using(var meter=level.CreateViewAccessor()){
       Check(meter.ReadInt32(4)==41&&meter.ReadInt64(8)>0,"coop8 volume bar when hidden");
       Call(volume,"Key","down");Call(volume,"Show",true,36);
       Check(meter.ReadInt32(4)==41,"no volume bar while panel visible");
    }
    Type live=lib.GetType("Live");
    var requests=live.GetField("asks",All).GetValue(null);
    live.GetField("on",All).SetValue(null,true);
    void chat(string by,string text)=>Call(live,"Said",(object)new object[]{new object[8],text,new object[]{by,"观众"}});
    chat("10","普通弹幕");chat("10","点歌 曲目 歌手");chat("10","点歌 曲目 歌手");chat("11","点歌：BV1xx411c7mD");
    var pending=(Array)Call(requests,"ToArray");
    Check(pending.Length==2&&(string)Get(pending.GetValue(0),"text")=="曲目 歌手"&&(string)Get(pending.GetValue(1),"text")=="BV1xx411c7mD","live name + artist, BV and per-user duplicate guard");
    ((IDictionary)live.GetField("lately",All).GetValue(null))["10"]=unchecked(Environment.TickCount-3100);
    chat("10","点歌 新曲");
    Check(((Array)Call(requests,"ToArray")).Length==3,"live after three seconds");
    var examples=new[]{"因为夏日将终","アヤノの幸福理論 じん","サマータイムレコード じん"};
    for(int i=0;i<examples.Length;i++)chat((100+i).ToString(),"点歌 "+examples[i]);
    var parsed=(Array)Call(requests,"ToArray");
    Check(parsed.Length==6&&examples.Select((q,i)=>(string)Get(parsed.GetValue(i+3),"text")==q).All(x=>x),
        "live parser preserves three real requests");
    Call(live,"StopForClient",new object[]{null});
    Check(((Array)Call(requests,"ToArray")).Length==0&&!(bool)live.GetField("on",All).GetValue(null),"client stops pending live requests");
    Type ly=lib.GetType("SongLyrics");
    string pref=Path.Combine(path,"lyricMode.txt");
    object make()=>Activator.CreateInstance(ly,new object[]{new Action<string>(s=>{}),pref});
    string followFile=Path.Combine(path,"smooth37.txt");
    if(File.Exists(followFile))File.Delete(followFile);
    int followMode(object lyrics)=>(int)ly.GetProperty("FollowMode",All).GetValue(lyrics);
    Check(followMode(make())==1&&!File.Exists(followFile),"first launch keeps smooth follow");
    foreach(string saved in new[]{"0","1","2","3","corrupt"}){
       File.WriteAllText(followFile,saved);
       Check(followMode(make())==(saved=="0"?0:saved=="2"?2:1),"follow preference "+saved);
    }
    object l=make();
    void message(string s)=>Call(l,"Message",s);
    void tick()=>Call(l,"Tick",new IntPtr(1),true);
    var cache=(IDictionary)Get(l,"cache");
    object parse(string s)=>Call(ly,"Parse",s);
    object lines=parse("[03:45.73]First\n[03:49.41]Second\n[03:51.29]Third\n[03:55.92]Next");
    cache["287794"]=lines;
    message("lystyle:4");message("lytime:1:226000:1:287794");tick();
    Check((string)Get(l,"shown")=="First","recover missed start at 226s");
    using(var mem=MemoryMappedFile.OpenExisting("Local\\HuntMusic.World.18."+Process.GetCurrentProcess().Id))
    using(var m=mem.CreateViewAccessor()){
       Call(l,"SetSmooth",true); tick();var id=m.ReadInt32(16);
       Check((m.ReadInt32(20)&115)==83,"world channel frost + playing + follow");
       Call(l,"SetSmooth",false);tick();
       Check((m.ReadInt32(20)&115)==19 && m.ReadInt32(16)==id && !(bool)Get(make(),"smooth37"),"same line after toggle, preference persisted");
       Call(l,"SetFollowMode",2);tick();
       Check(m.ReadInt32(16)==id && m.ReadInt32(20)==(0x140|19) && m.ReadInt32(3276)==3680 &&
             m.ReadInt64(40)!=3680 && File.ReadAllText(followFile)=="2" && followMode(make())==2,
             "range, legacy smooth bit and exact onset distinct from release duration");
       Call(l,"SetFollowMode",9);message("lyseek39:0");tick();
       Check(followMode(l)==2&&m.ReadInt32(16)==id,"ignore invalid mode and stale seek");
       message("lyseek39:1");tick();
       Check(m.ReadInt32(16)!=id&&m.ReadInt32(3264)==0,"short scrub discards previous anchor");
       Call(l,"SetSmooth",true);tick();
       Check(m.ReadInt32(20)==83&&m.ReadInt32(3276)==0&&followMode(make())==1,"legacy command clears range metadata");
       Call(l,"SetSmooth",true);message("lytime:1:229550:1:287794");tick();Check((string)Get(l,"shown")=="Second","line at 229.55s");
       message("lytime:1:231600:1:287794");tick();Check((string)Get(l,"shown")=="Third","line at 231.6s");
       message("lytime:1:231600:0:287794");tick();Check((m.ReadInt32(20)&1)==0,"pause clears overlay");
       message("lystyle:0");message("lystart:2:287794");message("lytime:2:226100:1:287794");tick();
       Check((string)Get(l,"shown")=="","disabled");
       message("lystyle:4");tick();Check((string)Get(l,"shown")=="First","enable mid-song");
       cache["88"]=parse("");message("lystart:3:88");message("lytime:3:226100:1:88");tick();
       Check((long)Get(l,"retryAt37")!=long.MaxValue,"missing lyrics scheduled");
       cache["88"]=lines;Set(l,"retryAt37",0L);tick();Check((string)Get(l,"shown")=="First","retry recovers without switching");
       cache["89"]=parse("");message("lystart:4:89");message("lytime:4:226100:1:89");
       for(int i=0;i<3;i++){Set(l,"retryAt37",0L);tick();}
       Check((int)Get(l,"attempts37")==4 && (long)Get(l,"retryAt37")==long.MaxValue,"bounded retries");
       message("lystart:5:287794");message("lytime:5:226100:1:287794");message("lytime:3:231600:1:88");tick();
       Check((string)Get(l,"shown")=="First" && (string)Get(l,"song")=="287794","old song ignored");
       for(int style=6;style<=8;style++){
          message("lystyle:"+style);
          foreach(bool follow in new[]{true,false}){
             Call(l,"SetSmooth",follow);tick();int flags=m.ReadInt32(20);
             Check((((flags>>4)&3)|((flags>>5)&4))==style-3 && ((flags&64)!=0)==follow,"style "+style+" follow "+follow);
          }
          Check((int)Get(make(),"style")==style,"persist "+style);
       }
       Call(l,"SetFollowMode",2);
       for(int style=1;style<=8;style++){
           message("lystyle:"+style);tick();
           int flags=m.ReadInt32(20);
           Check((flags&0x140)==0x140 && ((flags&4)!=0)==(style==3) && ((flags&8)!=0)==(style==2)
                 && (((flags>>4)&3)|((flags>>5)&4))==Math.Max(0,style-3),"range preserves theme "+style);
       }
       Call(l,"External",6,1,"Now","Soon",4000L,true,true);tick();
       Check((m.ReadInt32(20)&0x100)!=0 && m.ReadInt32(52)>0 && m.ReadInt32(3276)==0,"live preview is not an onset");
       cache["90"]=parse("[00:01.00]Quick\n[00:01.23]Second\n[00:02.30]\n[00:04.20]Next");
       message("lystart:7:90");message("lytime:7:1000:1:90");tick();
       Check(m.ReadInt32(3276)==230,"ultra-short line exact onset");
       message("lytime:7:1790:1:90");tick();
       Check(m.ReadInt32(3276)==0,"empty timestamp does not predict a new line");
    }
    var packet=Activator.CreateInstance(ly.GetNestedType("Packet"));
    var item=Activator.CreateInstance(ly.GetNestedType("Item"));
    item.GetType().GetProperty("lyric").SetValue(item,"[00:01.00]Local first\n[00:08.33]Local second\n[00:14.00]End");
    packet.GetType().GetProperty("lrc").SetValue(packet,item);
    Call(l,"DesktopText","777",packet);
    message("lytime:11:8950:1:777");tick();
    Check((string)Get(l,"shown")=="Local second","client local LRC mid-track");
    message("lytime:11:2200:1:777");tick();
    Check((string)Get(l,"shown")=="Local first","client backward seek");
    message("lytime:11:2200:0:777");tick();
    Check((string)Get(l,"shown")=="","client pause");
    message("lytime:11:2300:1:777");tick();
    Check((string)Get(l,"shown")=="Local first","client resume");
    long sampled=Stopwatch.Frequency*100;
    int sample(int ms,int lag,int on=1)=>(int)Call(l,"DesktopClock","lytime7:12:"+ms+":"+on+":777:"+sampled,
        sampled+lag*Stopwatch.Frequency/1000,DateTime.UtcNow.Ticks);
    Check(sample(8220,180)==180&&(long)Get(l,"sample21")==8400,"measured 180ms forwarded once");
    tick();Check((string)Get(l,"shown")=="Local second","forwarding crosses next lyric boundary");
    Check(sample(8220,180,0)==0&&(long)Get(l,"sample21")==8220,"paused sample not advanced");
    Check(sample(100,1500)==-1&&(long)Get(l,"sample21")==8220,"stale sample rejected");
    long utc=DateTime.UtcNow.Ticks;
    int wall(int drift,int age,int play=1)=>(int)Call(l,"DesktopClock","lytime7:12:8220:"+play+":777:u"+utc,
        sampled+drift*Stopwatch.Frequency,utc+age*TimeSpan.TicksPerMillisecond);
    Check(wall(21,180)==180 && (long)Get(l,"sample21")==8400,"21s game clock jump, live desktop lyric");
    tick();Check((string)Get(l,"shown")=="Local second","same track after quest clock jump");
    Check(wall(-21,30)==30 && wall(21,200,0)==0,"negative clock skew and pause");
    Check(wall(21,1251)==-1 && wall(21,-5)==-1 && wall(21,33)==33,"reject old/future and recover on fresh sample");
    Set(l,"advance24",150);sample(8200,0);tick();
    Check((string)Get(l,"shown")=="Local second","manual lyric lead in addition to transport");
    Set(l,"advance24",0);
    message("lystop:12");Call(l,"DesktopText","",null);
    Check((string)Get(l,"shown")==""&&Get(l,"localLines7")==null,"client detach clears text");
    var form=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(ms);
    GC.SuppressFinalize(form);
    Set(form,"Lyrics",l);Set(form,"level",19);
    Set(form,"desktopKeys5",true);
    Set(form,"js",Activator.CreateInstance(ms.GetField("js",All).FieldType));
    Set(l,"advance24",2000);Call(form,"ClientShift",50);
    Check((int)Call(form,"LoadOffset24")==2000,"client upper bound and save");
    Set(l,"advance24",-2000);Call(form,"ClientShift",-50);Call(form,"ClientShift",50);
    Check((int)Call(form,"LoadOffset24")==-1950,"client lower bound and release");
    Call(form,"AdjustTime24","0");Set(form,"desktopKeys5",false);
    Call(form,"ClientShift",50);Check((int)Get(l,"advance24")==0,"client shortcut inactive on built-in");
    foreach(string service in new[]{"ne","qq","bi"}){
      Set(form,"qq",service=="qq");Set(form,"bili",service=="bi");
      int mode=service=="ne"?0:service=="qq"?1:2;
      Call(form,"Dispatch10","smooth37:"+mode,null);
      Check(followMode(l)==mode&&followMode(make())==mode,"follow command before login "+service);
      string html=((string)Call(form,"Interface")).Replace("INIT_ALPHA","79").Replace("LYRICMODE11","6");
      Check(html.Contains("let smooth37="+mode+";")&&html.Contains("范围跟随")&&!html.Contains("INIT_SMOOTH37"),"follow UI "+service);
      File.WriteAllText(service+".html",html);
      Check(html.Contains("wishSort9")&&html.Contains("网易云原序")&&html.Contains("B 站原序"),"RC4 request UI "+service);
      Check(html.Contains("coopTest") && html.Contains("BILI="+(service=="bi"?"true":"false"))&&!html.Contains("INIT_BILI"),"combined "+service);
    }
    var hud=Activator.CreateInstance(lib.GetType("PlayerHud"));
    var bus=Activator.CreateInstance(lib.GetType("HudBus"),true);
    Call(hud,"Publish","{\"seq\":7,\"title\":\"旅行的意义\",\"artist\":\"陈绮贞\",\"source\":\"网易云 · 客户端\",\"state\":1,\"at\":12.5,\"len\":258,\"x\":111,\"y\":219,\"scale\":100}");
    long now=Stopwatch.GetTimestamp();
    var frame=Call(bus,"Read",now);
    Check((string)Get(frame,"title")=="旅行的意义"&&(int)Get(frame,"x")==111&&(double)Call(frame,"Position",now+Stopwatch.Frequency)>=13.5,"HUD unicode, independent clock and location");
    Check(Call(bus,"Read",now+5*Stopwatch.Frequency)==null,"HUD stale frame expiry");
    Call(hud,"Publish","{\"seq\":7,\"state\":2,\"at\":54,\"len\":258}");
    frame=Call(bus,"Read",Stopwatch.GetTimestamp());
    Check((double)Call(frame,"Position",now+2*Stopwatch.Frequency)==54,"HUD pause & seek freeze");
    using(var bitmap=new System.Drawing.Bitmap(96,96))
    using(var png=new MemoryStream()){
       bitmap.Save(png,System.Drawing.Imaging.ImageFormat.Png);
       Call(hud,"SetCover",Convert.ToBase64String(png.ToArray()));
       string artPath="";
       for(int i=0;i<50&&artPath=="";i++){
           Call(hud,"Publish","{\"seq\":8,\"state\":1,\"art\":\"client7:2\"}");
           Thread.Sleep(15);
           artPath=(string)Get(Call(bus,"Read",Stopwatch.GetTimestamp()),"cover");
       }
       Check(File.Exists(artPath),"client thumbnail through HUD channel");
       Call(hud,"Publish","{\"seq\":8,\"state\":1,\"fields\":126,\"art\":\"client7:2\",\"next\":\"下一首\"}");
       frame=Call(bus,"Read",Stopwatch.GetTimestamp());
       Check(!File.Exists(artPath)&&(string)Get(frame,"cover")==""&&(string)Get(hud,"art")==""&&(string)Get(frame,"next")=="下一首","disabling cover releases thumbnail without changing track");
       artPath="";
       for(int i=0;i<50&&artPath=="";i++){
           Call(hud,"Publish","{\"seq\":8,\"state\":1,\"fields\":127,\"art\":\"client7:2\",\"next\":\"后续曲目\"}");
           Thread.Sleep(15);
           frame=Call(bus,"Read",Stopwatch.GetTimestamp());
           artPath=(string)Get(frame,"cover");
       }
       Check(File.Exists(artPath)&&(string)Get(frame,"next")=="后续曲目","re-enable cover alongside next track");
       Call(hud,"Publish","{\"seq\":9,\"state\":1,\"art\":\"\"}");
       Check(!File.Exists(artPath)&&(string)Get(Call(bus,"Read",Stopwatch.GetTimestamp()),"cover")=="","old thumbnail removed on next track");
       Call(hud,"Dispose");
       Check(!File.Exists(artPath),"client thumbnail cleaned up");
    }
    Check(Call(bus,"Read",Stopwatch.GetTimestamp())==null,"HUD disconnect");
    Call(bus,"Dispose");
    Call(l,"Finish");
    Check(lib.GetType("HuntEntry").GetMethod("Boot",All)!=null,"entry");
    var ui=new StreamReader(lib.GetManifestResourceStream("ui")).ReadToEnd();
    Check(ui==File.ReadAllText("res_ui"),"embedded frontend");
 }
}


