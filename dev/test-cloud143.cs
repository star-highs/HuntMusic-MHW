// Use the actual assembly, WebView2 JS transport, redirects, and media clock.
// This fixture has its own profile. Every response is local. No game or login.
using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

partial class SwitchWebView {
    const string Page143=@"<!doctype html><meta charset=utf-8>
<div class=m-tophead><div class=head><img></div>
<a class=name href='/user/home?id=1001'>test</a></div><div id=g_player></div>
<script>
let ids=[],posts=[],queries=[],initial=true,pageLookups=0,directWrites=0;
// The website owns its transport. A raw form is rejected in this fixture.
window.nej={j:{bc0a(path,o){
 const body=new URLSearchParams(o.data);
 if(o.method!=='post'||o.type!=='json'||!o.cookie)throw Error('client options');
 if(path==='/api/user/playlist'){
  if(body.get('uid')!=='1001')throw Error('wrong owner');
  pageLookups++
 }
 window.fetch(path,{body,page:true}).then(r=>r.json()).then(o.onload,o.onerror)
}}};
window.fetch=async (path,opt)=>{
 let q=new URL(path,location.origin),p=q.pathname,reply={code:200};
 if(p==='/api/song/enhance/player/url/v1'){
   const id=JSON.parse(q.searchParams.get('ids'))[0],level=q.searchParams.get('level');
   queries.push([id,level]);
   const standard=level==='standard';
   await new Promise(r=>setTimeout(r,80));
   reply.data=[{id,code:200,br:standard?128002:320001,time:90000,freeTrialInfo:null,type:'mp3',
    url:'http://hm-test-143.music.126.net/'+id+'-'+level+'.mp3'}]
 }else if(p==='/api/song/like/get'){
   if(initial){initial=false;await new Promise(r=>setTimeout(r,1450))}
   reply.ids=ids
 }else if(p==='/api/user/playlist')reply.playlist=[{id:91,userId:1001,specialType:5}];
 else if(p==='/api/v6/playlist/detail')reply.playlist={id:91,userId:1001,specialType:5,trackCount:ids.length,trackIds:ids.map(id=>({id}))};
 else if(p==='/api/playlist/manipulate/tracks'){
   if(!opt.page){directWrites++;return {ok:true,status:200,json:async()=>({code:400})}}
   const op=opt.body.get('op'), list=JSON.parse(opt.body.get('trackIds'));
   if(opt.body.get('pid')!=='91'||list.length!==1||list[0]!==3000000001)throw Error('bad list');
   posts.push(op);
   if(posts.length===2)reply.code=400;
   else ids=op==='add'?list:[]
 }else reply.code=404;
 return {ok:true,status:200,json:async()=>reply}
};
</script>";
    static int routes143,redirect143;
    static void Local143(WebView2 view){
        view.CoreWebView2InitializationCompleted+=(sender,done)=>{
            if(!done.IsSuccess){failed=done.InitializationException;return;}
            var core=view.CoreWebView2;
            core.IsMuted=true;
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(sender2,e)=>{
                var uri=new Uri(e.Request.Uri);
                if(uri.Scheme!="http"&&uri.Scheme!="https")return;
                var env=core.Environment;
                if(view==ui&&uri.Host=="audio.huntmusic.invalid"){
                    routes143++;
                    Call(host,"AudioRequest",sender2,e);
                    return;
                }
                if(view!=ui&&uri.Host=="music.163.com"&&e.ResourceContext==CoreWebView2WebResourceContext.Document){
                    e.Response=env.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(Page143)),200,"OK","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
                    return;
                }
                if(view==ui&&uri.Host=="hm-test-143.music.126.net"&&uri.Scheme=="https"){
                    redirect143++;
                    if(uri.AbsolutePath.EndsWith("00002-exhigh.mp3")){
                        e.Response=env.CreateWebResourceResponse(null,503,"Fixture","Cache-Control: no-store");return;
                    }
                    int offset=0;
                    var range=e.Request.Headers.GetHeader("Range")??"";
                    if(range.StartsWith("bytes="))int.TryParse(range.Substring(6).Split('-')[0],out offset);
                    offset=Math.Max(0,Math.Min(silence.Length-1,offset));
                    var type=uri.AbsolutePath.EndsWith("00001-exhigh.mp3")?"application/octet-stream":"audio/wav";
                    var header="Content-Type: "+type+"\r\nCache-Control: no-store\r\nAccept-Ranges: bytes\r\nContent-Length: "+(silence.Length-offset);
                    bool partial=range.StartsWith("bytes=");
                    if(partial)header+="\r\nContent-Range: bytes "+offset+"-"+(silence.Length-1)+"/"+silence.Length;
                    e.Response=env.CreateWebResourceResponse(new MemoryStream(silence,offset,silence.Length-offset,false),
                        partial?206:200,partial?"Partial Content":"OK",header);return;
                }
                e.Response=env.CreateWebResourceResponse(null,404,"No external network","Cache-Control: no-store");
            };
        };
    }
    static async Task Cloud143(){
        string path=Path.GetFullPath("cloud-sandbox");
        Directory.CreateDirectory(path);
        Set(asm.GetType("Paths16"),"current",path);
        File.WriteAllText(Path.Combine(path,"gameAudio37.txt"),"0");
        File.WriteAllText(Path.Combine(path,"lyricMode.txt"),"0");
        using(host=(Form)Activator.CreateInstance(music,new object[]{(Action)(()=>{})}))
        using(var timer=new Timer{Interval=100}){
            Set(host,"starting",true);Set(host,"level",0);Set(host,"savedVolume",0);Set(Get(host,"Lyrics"),"style",0);
            host.SetBounds(-28000,-28000,1280,720);host.Opacity=0;host.ShowInTaskbar=false;
            host.ControlAdded+=(sender,args)=>{if(args.Control is WebView2 v)Local143(v);};
            host.Show();
            var opts=new CoreWebView2EnvironmentOptions("--mute-audio --autoplay-policy=no-user-gesture-required --host-resolver-rules=\"MAP * ~NOTFOUND\" --disable-background-networking --no-proxy-server");
            var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(path,"UI"),opts);
            ui=new WebView2{Dock=DockStyle.Fill};host.Controls.Add(ui);ui.BringToFront();_=ui.Handle;
            await ui.EnsureCoreWebView2Async(env);Set(host,"ui",ui);
            var panel=ui.CoreWebView2;
            panel.WebMessageReceived+=(s,e)=>{
                try{
                    var m=e.TryGetWebMessageAsString();
                    if(m.StartsWith("cloud")||m.StartsWith("track10:")||m.StartsWith("like38:")||m.StartsWith("likes38:")||m=="pauseweb")
                        Call(host,"Command",m,(Action)(()=>{}));
                }catch(Exception x){failed=x;}
            };
            // Exercise the direct compatibility path without contacting any CDN.
            await panel.AddScriptToExecuteOnDocumentCreatedAsync("window.testMediaSource=window.MediaSource;window.MediaSource=undefined;window.errors10=[];addEventListener('error',e=>errors10.push(e.message));");
            ui.NavigateToString(((string)Call(host,"Interface")).Replace("INIT_ALPHA","80").Replace("LYRICMODE11","0"));
            await WaitFor("window.liveTest&&typeof library10==='function'");
            Set(host,"html27",true);
            Set(host,"bridge",Call(host,"Read","bridge"));
            await (Task)Call(host,"PrepareLibrary10",env);
            var web=(WebView2)Get(host,"web");
            timer.Tick+=(o,e)=>{try{Call(host,"Tick10");}catch(Exception ex){failed=ex;}};
            timer.Start();
            try{
                await WaitFor("account==='1001'&&!!pending38");
                await Js(@"window.select143=n=>{
                  route='list:22';
                  pageData({title:'tracks',route,rows:[[String(n),'fixture','test','1:30',false,'','open']],cards:[]});
                  choose(0)
                };select143(3000000001);$('heart38').click()");
                await WaitFor("liked38?.has('3000000001')&&!pending38");
                await Js("$('heart38').click()");
                await WaitFor("!pending38&&$('heartNotice143').textContent.includes('400')&&liked38.has('3000000001')");
                await Js("$('heart38').click()");
                await WaitFor("!pending38&&!liked38.has('3000000001')");
                if(await web.ExecuteScriptAsync("posts.join()")!="\"add,del,del\"")throw new Exception("Heart retry or lost click");
                if(await web.ExecuteScriptAsync("pageLookups===3&&directWrites===0")!="true")throw new Exception("Incorrect web client routing");
                Console.WriteLine("PASS real assembly, web client, queued first heart, service 400, manual retry, no form replay");
                await WaitFor("local&&engine.currentTime>.35&&engine.dataset.kbps142==='320'");
                Console.WriteLine("PASS WebView2 decimal ID, 320001, 302 and octet-stream media clock");
                await Js("select143(3000000002)");
                await WaitFor("local&&engine.currentTime>.35&&engine.dataset.kbps142==='128'");
                if(await web.ExecuteScriptAsync("queries.map(a=>a[1]).join()")!="\"exhigh,exhigh,standard\"")
                    throw new Exception("Missing account fallback or repeated lookup");
                if(await Js("window.errors10.length")!="0")throw new Exception("JS errors");
                Console.WriteLine("PASS failed high quality -> same account standard, 128002, actual decoder");
                // Range fetches share a lookup, while retries and account changes
                // must never reuse another attempt's response.
                Task<Tuple<Uri,int>> address(string load)=>
                    (Task<Tuple<Uri,int>>)Call(host,"CloudAddress143","3000000002",load,true);
                var nonce=(await Js("engine.dataset.load142")).Trim('"');
                var reused=await address(nonce);
                if(reused?.Item2!=128||await web.ExecuteScriptAsync("queries.length")!="3")
                    throw new Exception("Range request repeated account lookup");
                var first=address("10001");
                var second=address("10001");
                await Task.WhenAll(first,second);
                if(first.Result?.Item1==null||first.Result?.Item1!=second.Result?.Item1||
                   await web.ExecuteScriptAsync("queries.length")!="4")
                    throw new Exception("Concurrent range requests not coalesced");
                var old=address("10002");
                Set(host,"wishEpoch",(int)Get(host,"wishEpoch")+1);
                if(await old!=null)throw new Exception("Old session accepted an in-flight response");
                int requested=int.Parse(await web.ExecuteScriptAsync("queries.length"));
                var fresh=await address("10001");
                if(fresh?.Item2!=128||int.Parse(await web.ExecuteScriptAsync("queries.length"))!=requested+1)
                    throw new Exception("Account change reused old result");
                Console.WriteLine("PASS duplicate and concurrent range requests, retries, stale sessions");
                await CheckStreaming143();
            }finally{
                timer.Stop();
                Console.WriteLine("routes "+routes143+" CDN "+redirect143+" UI "+await Js("[engine?.error?.code,engine.readyState,engine.networkState,engine.dataset.kbps142,$('heartNotice143').textContent,window.errors10]"));
                Console.WriteLine("page "+Get(host,"access")+" "+await web.ExecuteScriptAsync("[posts,queries,typeof __huntRun8]"));
                Call(host,"StopSite");
            }
        }
    }
    public static async Task Run143(){
        CoreWebView2Environment.SetLoaderDllFolderPath(Environment.CurrentDirectory);
        await Cloud143();
    }
}
class CloudProbe143{
    [STAThread] static void Main(){
        Console.OutputEncoding=Encoding.UTF8;Application.EnableVisualStyles();
        using(var context=new Control()){
            _=context.Handle;
            EventHandler run=null;
            run=async(o,e)=>{
                Application.Idle-=run;
                try{await SwitchWebView.Run143();}
                catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
                finally{Application.ExitThread();}
            };
            Application.Idle+=run;Application.Run();
        }
    }
}
