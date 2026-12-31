// Integration test for the actual Player DLL. Every remote request in these
// isolated profiles is answered locally. A 90-second silent WAV drives the
// real Chromium clock; no service login, song, game or sound device setting.
using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

partial class SwitchWebView {
    const BindingFlags All=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    static Assembly asm=Assembly.LoadFrom("HuntMusicPlayer.dll");
    static Type music=asm.GetType("MusicSite");
    static object Get(object o,string name)=>music.GetField(name,All).GetValue(o);
    static void Set(object o,string name,object value)=>(o as Type??o.GetType()).GetField(name,All).SetValue(o is Type?null:o,value);
    static object Call(object o,string method,params object[] args)=>music.GetMethod(method,All).Invoke(o,args);
    static WebView2 ui;
    static Form host;
    static Exception failed;
    static int loads,stops,players,commands;
    static byte[] silence=Silence();
    static byte[] Silence(){
        using(var data=new MemoryStream())
        using(var w=new BinaryWriter(data)){
            int count=8000*2*90;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(count+36);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);
            w.Write((short)1);w.Write((short)1);w.Write(8000);w.Write(16000);
            w.Write((short)2);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(count);w.Write(new byte[count]);
            return data.ToArray();
        }
    }
    static void Intercept(WebView2 v,Func<WebView2,Exception,bool> cancelled=null){
        v.CoreWebView2InitializationCompleted+=(sender,done)=>{
            if(!done.IsSuccess){
                if(cancelled==null||!cancelled(v,done.InitializationException))failed=done.InitializationException;
                return;
            }
            var core=v.CoreWebView2;
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(s,e)=>{
                var uri=new Uri(e.Request.Uri);
                if(uri.Scheme!="https"&&uri.Scheme!="http")return;
                var env=core.Environment;
                if(uri.Host=="audio.huntmusic.invalid"||uri.AbsolutePath=="/silent.wav"){
                    int offset=0;
                    string range=e.Request.Headers.GetHeader("Range")??"";
                    if(range.StartsWith("bytes="))int.TryParse(range.Substring(6).Split('-')[0],out offset);
                    offset=Math.Max(0,Math.Min(offset,silence.Length-1));
                    bool partial=range.StartsWith("bytes=");
                    var headers="Content-Type: audio/wav\r\nAccept-Ranges: bytes\r\nContent-Length: "+(silence.Length-offset);
                    if(partial)headers+="\r\nContent-Range: bytes "+offset+"-"+(silence.Length-1)+"/"+silence.Length;
                    e.Response=env.CreateWebResourceResponse(new MemoryStream(silence,offset,silence.Length-offset,false),
                        partial?206:200,partial?"Partial Content":"OK",headers);
                    loads++;return;
                }
                if(e.ResourceContext!=CoreWebView2WebResourceContext.Document){
                    e.Response=env.CreateWebResourceResponse(null,404,"Local test","");return;
                }
                string page="<!doctype html><meta charset='utf-8'><body>";
                if(uri.AbsolutePath.Contains("/songDetail/")){
                    players++;
                    page+=@"<div class='player_music__info'><a href=''></a></div>
                    <audio src='/silent.wav'></audio><script>
                    document.querySelector('a').href=location.href;
                    document.querySelector('audio').play().catch(()=>{})
                    </script>";
                }else{
                    page+=@"<script>
                    const key=location.host==='y.qq.com'?'qq':location.host==='www.bilibili.com'?'bi':'ne';
                    window.__huntRun8=c=>c==='state'?true:c==='identity'?null:
                       c==='sync'||c==='pulse'?{guest17:false,ready:true,user:key,uid:key==='qq'?'':key==='ne'?'1001':'1002'}:true;
                    </script>";
                }
                e.Response=env.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(page)),200,"OK",
                     "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
            };
        };
    }
    static Task<string> Js(string code)=>ui.ExecuteScriptAsync(code);
    static async Task WaitFor(string predicate,int timeout=9500){
        var watch=Stopwatch.StartNew();
        while(watch.ElapsedMilliseconds<timeout){
            if(failed!=null)throw failed;
            if(await Js("!!("+predicate+")")=="true")return;
            await Task.Delay(60);
        }
        throw new Exception("Timeout "+predicate+" "+await Js(
            "[library10(),typeof liveTest,document.body.className,local,webTrack,webTime,webSeen,stream,index,engine.currentTime,engine.readyState,$('queueInfo').textContent,$('msg').textContent,window.errors10]"));
    }
    static async Task Check(string test,string label){
        if(await Js("!!("+test+")")!="true")throw new Exception(label+" "+await Js("[checkpoint(),window.saved10,window.errors10]"));
        Console.WriteLine("PASS "+label);
    }
    static async Task Tab(string key){
        await Js("document.querySelectorAll('#services button')["+ (key=="ne"?1:key=="qq"?2:3)+"].click()");
        await WaitFor("library10()==='"+key+"'&&!document.body.classList.contains('locked')&&$('nick').textContent==='"+key+"'");
    }
    static void Route(string msg){
        if(msg=="list:history"||msg=="list:historyMore"||msg=="list:later"){
            Call(host,"Command",msg,(Action)(()=>{}));return;
        }
        if(msg=="pauseweb"||msg.StartsWith("lystop:"))stops++;
        if(msg.StartsWith("platform:")||msg.StartsWith("track10:")||msg.StartsWith("qroute23:")||
            msg.StartsWith("bind:")||msg=="pauseweb"||msg=="play"||msg.StartsWith("mode:")||
            msg.StartsWith("seek:")||msg.StartsWith("vol:")||msg.StartsWith("lystart:")||msg.StartsWith("lystop:")){
            commands++;Call(host,"Command",msg,(Action)(()=>{}));
        }
    }
    static async Task CheckPersonalLists(){
        // Use the embedded Bilibili bridge and real cross-WebView transport.
        // No account data, remote requests or media are needed for list rendering.
        var web=(WebView2)Get(host,"web");
        string bridge=(string)Get(host,"bridge");
        var installed=await web.ExecuteScriptAsync(@"(()=>{
          window.oldRun13=window.__huntRun8;
          window.oldFetch13=window.fetch;
          window.fetch=async url=>{
            const u=new URL(url);
            let data=null;
            if(u.pathname==='/x/web-interface/nav')data={isLogin:true,mid:1002,uname:'bi'};
            if(u.pathname==='/x/v2/history/toview')data={list:[{bvid:'BV1000000010',title:'待看',duration:90,videos:4}]};
            if(u.pathname==='/x/web-interface/history/cursor')data={list:[{
               title:'最近视频',author_name:'演示',duration:100,history:{business:'archive',bvid:'BV1000000001',page:2,part:'选集'}
            }]};
            return {ok:true,json:async()=>({code:data?0:-404,data})}
          };
          const run="+bridge+@";
          run('state');
          window.__huntRun8=c=>c==='sync'||c==='list:later'||c==='list:history'?run(c):oldRun13(c);
          return true
        })()");
        if(installed!="true")throw new Exception("Bilibili fixture setup");
        try{
            await Js("document.querySelector('[data-tab=\"list:history\"]').click()");
            await WaitFor("activePage?.route==='list:history'&&activePage.rows[0]?.[0]==='BV1000000001p2'");
            await Js("document.querySelector('[data-tab=\"list:later\"]').click()");
            await WaitFor("activePage?.route==='list:later'&&activePage.rows[0]?.[7]===4");
            if(await Js("account==='1002'&&index===-1&&!cache.has('list:history')")!="true")
                throw new Exception("Unexpected Bilibili playback or history cache");
            Console.WriteLine("PASS embedded Bilibili history and watch later through WebView2");
        }finally{
            await web.ExecuteScriptAsync("window.__huntRun8=oldRun13;window.fetch=oldFetch13");
        }
    }
    static async Task Run(string start){
        string folder=Path.GetFullPath("qa-"+start);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"gameAudio37.txt"),"0");
        File.WriteAllText(Path.Combine(folder,"lyricMode.txt"),"0");
        Set(asm.GetType("Paths16"),"current",folder);
        using(host=(Form)Activator.CreateInstance(music,new object[]{(Action)(()=>{})}))
        using(var timer=new Timer{Interval=80}){
            Set(host,"qq",start=="qq");Set(host,"bili",start=="bi");
            Set(host,"starting",true);
            Set(Get(host,"Lyrics"),"style",0);
            host.SetBounds(-25000,-25000,1440,765);host.Opacity=0;
            host.ControlAdded+=(o,e)=>{if(e.Control is WebView2 v)Intercept(v);};
            host.Show();
            var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"UI"),
                new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            ui=new WebView2{Dock=DockStyle.Fill};host.Controls.Add(ui);ui.BringToFront();_=ui.Handle;
            await ui.EnsureCoreWebView2Async(env);Set(host,"ui",ui);
            var panel=ui.CoreWebView2;
            panel.WebMessageReceived+=(s,e)=>{try{Route(e.TryGetWebMessageAsString());}catch(Exception x){failed=x;}};
            await panel.AddScriptToExecuteOnDocumentCreatedAsync(
                "window.errors10=[];addEventListener('error',e=>errors10.push(e.message));");
            ui.NavigateToString(((string)Call(host,"Interface")).Replace("INIT_ALPHA","80").Replace("LYRICMODE11","0"));
            await WaitFor("window.liveTest&&typeof library10==='function'");
            Set(host,"html27",true);
            foreach(string key in new[]{"ne","bi","qq"}){
                var service=Call(host,"Service10",key);
                ((Control)Get(service,"audioHost34")).ControlAdded+=(o,e)=>Intercept((WebView2)e.Control);
            }
            await (Task)Call(host,"EnsureLibrary10");
            timer.Tick+=(o,e)=>{try{Call(host,"Tick10");}catch(Exception x){failed=x;}};
            timer.Start();
            await WaitFor("!document.body.classList.contains('locked')&&$('nick').textContent==='"+start+"'");
            if(start=="bi"){
                await CheckPersonalLists();
                var cloud=Call(host,"Service10","ne");
                await (Task)Call(cloud,"EnsureLibrary10");
                var view=(WebView2)Get(cloud,"web");
                for(int i=0;i<55&&!(bool)Get(cloud,"navigated");i++)await Task.Delay(80);
                if(!(bool)Get(cloud,"navigated"))throw new Exception("Cloud navigation in background");
                await view.ExecuteScriptAsync("window.original10=__huntRun8;window.__huntRun8=c=>c==='state'?null:original10(c)");
                Route("track10:ne:911");Route("bind:911:20:order:201");
                await Task.Delay(130);
                Route("track10:bi:912");
                await view.ExecuteScriptAsync("window.__huntRun8=original10");
                if(!await (Task<bool>)Call(cloud,"CloudReady10"))throw new Exception("Cold cloud readiness");
                await Task.Delay(280);
                if((bool)Get(cloud,"webSelected")||view.Visible)throw new Exception("Stale cloud bind");
                await Check("library10()==='bi'&&!document.body.classList.contains('locked')",start+" off-tab cloud login check and stale bind cancellation");
                await view.ExecuteScriptAsync("window.__huntRun8=c=>c.startsWith('prepare:')?false:original10(c)");
                Route("track10:ne:913");Route("bind:913:20:order:201");
                await Task.Delay(240);
                if((bool)Get(cloud,"webSelected"))throw new Exception("Failed account player left selected");
                await view.ExecuteScriptAsync("window.__huntRun8=original10");
                Console.WriteLine("PASS account player prepare failure restores local output");
            }
            await Js(@"window.at10=()=>local?engine.currentTime:webTime;
                window.checkpoint=()=>JSON.stringify([stream,index,queue.map(t=>t[0]),order,priority38,level,queueTitle]);
                window.start10=()=>{
                  const k=library10(),ids=k==='qq'?['0020mock100','0020mock101']:k==='ne'?['201','202']:['BV1xx411c7mD','BV1xx411c7mE'];
                  route='list:71';
                  pageData({title:'test '+k,route,rows:ids.map((id,i)=>[id,k+i,'test','1:30',false,'','open']),cards:[]});choose(0)
                }");
            string[] tags=start=="ne"?new[]{"ne","qq","bi"}:start=="qq"?new[]{"qq","bi","ne"}:new[]{"bi","ne","qq"};
            for(int i=0;i<tags.Length;i++){
                string key=tags[i],other=tags[(i+1)%3];
                if(i!=0)await Tab(key);
                await Js("start10()");
                await WaitFor("source10(queue[index])==='"+key+"'&&at10()>.22&&"+(key=="qq"?"webSeen&&webRunning36":"local&&!engine.paused"));
                var owner=Get(host,"owner10");
                var before=Get(owner,"player");int n=stops,m=players;
                await Js("window.saved10=checkpoint();window.silent10=engine;window.then10=at10()");
                await Tab(other);await Task.Delay(520);
                string mixed="{\"artist\":\"test\",\"avatar\":\"\",\"guest17\":false,\"ready\":true,\"uid\":\""+
                    (key=="ne"?"1001":key=="bi"?"1002":"")+"\",\"user\":\""+key+"\"}";
                Call(owner,"PostCatalog10",mixed);
                await Task.Delay(60);
                await Check("$('nick').textContent==='"+other+"'&&library10()==='"+other+"'",start+" "+key+" background metadata stays off "+other);
                await Check("saved10===checkpoint()&&silent10===engine&&at10()>then10+.16&&errors10.length===0",start+" "+key+" clock continues in "+other);
                if(!ReferenceEquals(owner,Get(host,"owner10"))||!ReferenceEquals(before,Get(owner,"player"))||n!=stops||m!=players)
                    throw new Exception("Player changed or paused");
                if(i==0){
                    var current=Get(host,"front10");
                    Call(current,"View",true);
                    await WaitFor("!$('back').hidden");
                    Call(current,"View",false);
                    await WaitFor("$('back').hidden");
                    await Check("saved10===checkpoint()&&silent10===engine",start+" secondary official page and back");
                    await Js("window.then10=at10()");
                    host.Hide();
                    await Task.Delay(850);
                    host.Show();
                    await WaitFor("at10()>then10+.35");
                    await Check("saved10===checkpoint()&&silent10===engine&&errors10.length===0",start+" keep playing while panel is hidden");
                }
                if(i==1){
                    var initialView=(WebView2)Get(host,"web");
                    Call(host,"RestoreCatalog10",initialView.CoreWebView2);
                    await Task.Delay(190);
                    await Check("saved10===checkpoint()&&silent10===engine&&library10()==='"+other+"'&&errors10.length===0",start+" background catalog recovery");
                }
                await Js("audioCommand('play')");
                await WaitFor(key=="qq"?"webSeen&&!webRunning36":"engine.paused");
                await Js("jump(270,true)");
                await WaitFor("Math.abs(at10()-24.3)<.22");
                await Tab(tags[(i+2)%3]);await Tab(key);
                await Check("saved10===checkpoint()&&Math.abs(at10()-24.3)<.22&&silent10===engine",start+" "+key+" pause & seek on another library");
                await Js("audioCommand('play')");
                await WaitFor("at10()>24.55");
                await Tab(other);
                if(key=="qq"){
                    // Model route changes without opening Windows loopback.
                    // The fixture serves only a silent WAV, including the video tag.
                    Set(host,"connecting23",true);
                    Set(host,"relay",true);
                    await (Task)Call(host,"OutputLevel10");
                    var qq=(WebView2)Get(owner,"player");
                    if((int)Call(host,"AudioBrowser10")!=(int)qq.CoreWebView2.BrowserProcessId)
                        throw new Exception("QQ route does not follow the playing browser");
                    var graph=await qq.ExecuteScriptAsync(@"(()=>{
                        const out=window.__huntOutput,ctx=new AudioContext();
                        const source=ctx.createMediaElementSource(out.node);
                        if(source.connect(ctx.destination)!==ctx.destination)return false;
                        source.disconnect(ctx.destination);source.connect(ctx.destination);
                        const video=window.video13=document.createElement('video');
                        video.volume=.42;video.src='/silent.wav';document.body.appendChild(video);
                        video.play().catch(()=>{});
                        return out.cast13&&out.vol>0&&out.vol<=.0068+1e-8&&out.node.volume===1&&video.volume===out.vol
                    })()");
                    if(graph!="true")throw new Exception("QQ media graph or video was not routed");
                    Set(host,"relay",false);
                    await (Task)Call(host,"OutputLevel10");
                    if(await qq.ExecuteScriptAsync("!__huntOutput.cast13&&Math.abs(video13.volume-.42)<1e-8")!="true")
                        throw new Exception("QQ video volume not restored");
                    Set(host,"relay",true);
                    await (Task)Call(host,"OutputLevel10");
                }
                await Js("audioCommand('next')");
                await WaitFor("index===1&&at10()<8&&at10()>.15&&"+(key=="qq"?"webSeen&&webRunning36":"local&&!engine.paused"));
                await Check("source10(queue[index])==='"+key+"'&&library10()==='"+other+"'&&errors10.length===0",start+" "+key+" next while browsing "+other);
                if(key=="qq"){
                    var qq=(WebView2)Get(owner,"player");
                    if(await qq.ExecuteScriptAsync("__huntOutput.cast13&&__huntOutput.node.volume===__huntOutput.vol&&__huntOutput.vol>0&&__huntOutput.vol<=.0068+1e-8")!="true")
                        throw new Exception("QQ new track lost relay volume");
                    Set(host,"relay",false);
                    await (Task)Call(host,"OutputLevel10");
                    Set(host,"connecting23",false);
                    Console.WriteLine("PASS "+start+" QQ Web Audio, video, route restore and next-track attenuation");
                }
            }
            await Js(@"for(let i=0;i<6;i++)for(const k of ['netease','qq','bili'])raw('platform:'+k);raw('platform:netease')");
            await WaitFor("library10()==='ne'&&!document.body.classList.contains('locked')");
            await Task.Delay(580);
            await Check("index===1&&at10()>.5&&errors10.length===0",start+" rapid switches");
            // Model the local volume left by a previous process-loopback route.
            // Calling the production fallback must restore direct output without
            // opening a capture device or modifying any system volume setting.
            await Js("window.cast22=true;adjust(engine)");
            await (Task)Call(host,"OutputLevel10");
            await Check("!window.cast22&&Math.abs(engine.volume-(level/100)**2)<1e-6",start+" direct volume after relay fallback");
            timer.Stop();
            Call(host,"StopSite");
        }
    }
    [STAThread]static void Main(string[] args){
        Console.OutputEncoding=Encoding.UTF8;
        Application.EnableVisualStyles();
        using(var context=new Control()){
            _=context.Handle;
            EventHandler run=null;
            run=async (o,e)=>{
                Application.Idle-=run;
                try{
                    CoreWebView2Environment.SetLoaderDllFolderPath(Environment.CurrentDirectory);
                    foreach(var key in args.Length>0?args:new[]{"ne","bi","qq"})await Run(key);
                    Console.WriteLine("PASS real WebView audio clocks. WAV requests "+loads+" QQ fixture loads "+players+" routed commands "+commands);
                }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
                finally{Application.ExitThread();}
            };
            Application.Idle+=run;Application.Run();
        }
    }
}
