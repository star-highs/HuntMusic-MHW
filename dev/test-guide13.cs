// Production WinForms and WebView2 callbacks, isolated browser profiles, local
// HTTP fixtures. Only the render heartbeat and foreground key states are faked.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

class GuideTest {
    const BindingFlags All=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    static readonly Assembly Lib=Assembly.LoadFrom("HuntMusicPlayer.dll");
    static object Get(object o,string name)=>o.GetType().GetField(name,All).GetValue(o);
    static void Set(object o,string name,object value)=>(o as Type??o.GetType()).GetField(name,All).SetValue(o is Type?null:o,value);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,All).Invoke(o,args);
    static Form host;
    static WebView2 UI=>(WebView2)Get(host,"ui");
    static WebView2 Account=>(WebView2)Get(host,"web");
    static Exception failure;
    static int requests;
    static void Check(bool value,string label){
        if(!value)throw new Exception(label);
        Console.WriteLine("PASS guide "+label);
    }

    static void Mock(WebView2 view,bool offline){
        view.CoreWebView2InitializationCompleted+=(sender,done)=>{
            if(!done.IsSuccess){failure=done.InitializationException;return;}
            var core=view.CoreWebView2;
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(o,e)=>{
                var uri=new Uri(e.Request.Uri);
                if(uri.Scheme!="https"&&uri.Scheme!="http")return;
                requests++;
                string page="<!doctype html><script>window.__huntRun8=c=>c==='state'?false:c==='login'</script>";
                if(offline||e.ResourceContext!=CoreWebView2WebResourceContext.Document)
                    e.Response=core.Environment.CreateWebResourceResponse(null,503,"Offline","");
                else
                    e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(page)),200,"OK",
                        "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
            };
        };
    }

    static async Task Wait(string js,Func<bool> native,int timeout=16000){
        var watch=Stopwatch.StartNew();
        while(watch.ElapsedMilliseconds<timeout){
            if(failure!=null)throw failure;
            if((bool)Get(host,"html27")&&native()&&await UI.ExecuteScriptAsync("!!("+js+")")=="true")return;
            await Task.Delay(50);
        }
        throw new Exception("Timeout "+js+" access="+Get(host,"access")+" step="+Get(host,"step")+
            " html="+Get(host,"html27")+" visible="+Account?.Visible+" dialog="+Get(Get(host,"bindings"),"Dialog")+
            " deferred="+Get(host,"deferLogin13")+" info="+((Label)Get(host,"info")).Text);
    }

    static async Task Run(bool offline){
        string folder=Path.GetFullPath("qa-"+(offline?"offline":"guest"));
        Directory.CreateDirectory(folder);
        string ini=Path.Combine(folder,"Hotkeys.ini");
        if(File.Exists(ini))File.Delete(ini);
        File.WriteAllText(Path.Combine(folder,"gameAudio37.txt"),"0");
        File.WriteAllText(Path.Combine(folder,"lyricMode.txt"),"0");
        Set(Lib.GetType("Paths16"),"current",folder);
        using(var panel=(Form)Activator.CreateInstance(Lib.GetType("PanelMusic")))
        using(host=(Form)Activator.CreateInstance(Lib.GetType("MusicSite"),new object[]{(Action)(()=>{})})){
            ((Timer)Get(panel,"timer")).Stop();
            var keys=Get(panel,"binding13");
            var hot=Get(panel,"hot");
            bool First(bool focus)=>(bool)Call(panel,"FirstOpen13",focus);
            Check(!First(false)&&!First(true),"no prompt without focus or renderer heartbeat");
            var bus=(MemoryMappedViewAccessor)Get(Get(panel,"guide13"),"mem");
            Set(panel,"nextGuide13",0L);
            bus.Write(0,Stopwatch.GetTimestamp());
            Check(First(true)&&!First(true),"one-shot after renderer heartbeat");
            Call(panel,"Finish33");
            Set(host,"bindings",keys);
            Set(Get(host,"Lyrics"),"style",0);
            host.SetBounds(-25000,-25000,1440,765);host.Opacity=0;
            host.ControlAdded+=(s,e)=>{if(e.Control is WebView2 view)Mock(view,offline);};
            int count=requests;
            host.Show();
            await Wait("$('prefs13')?.open&&$('bind130').textContent==='Home'&&document.activeElement===$('save13')",
                ()=>(bool)Get(keys,"Dialog")&&requests>count&&(string)Get(host,"access")==(offline?"retry":"login"));
            Check(!Account.Visible&&UI.Visible&&!Account.CoreWebView2.Settings.IsWebMessageEnabled,
                  (offline?"offline":"guest")+" native login does not cover the keyboard prompt");
            Check(await UI.ExecuteScriptAsync(@"(()=>{
                const b=$('save13'),r=b.getBoundingClientRect();
                return document.elementFromPoint(r.left+r.width/2,r.top+r.height/2)===b
            })()")=="true","save button reachable with mouse");
            if(!offline)await UI.ExecuteScriptAsync(@"$('bind130').click();
                dispatchEvent(new KeyboardEvent('keydown',{code:'KeyM',ctrlKey:true,cancelable:true}))");
            await UI.ExecuteScriptAsync("$('save13').click()");
            await Wait("!$('prefs13').open",()=>File.Exists(ini)&&!(bool)Get(keys,"Dialog")&&Account.Visible==!offline);
            string menu=offline?"Home":"Ctrl+M";
            Check(File.ReadAllText(ini).Contains("Menu="+menu+"\r\n")&&!(bool)Get(keys,"First"),
                "saved "+menu+" through production web messages and restored login visibility");
            int code=offline?36:77,mask=offline?0:1;
            string Poll(int key)=>(string)Call(keys,"Poll",hot,new Func<int,bool>(vk=>key==vk),true,mask,500L);
            host.Hide();
            Check(Poll(0)==null&&Poll(code)=="home"&&Poll(code)==null,"chosen key reopens without repeat");
            host.Show();
            if(!offline){
                await Wait("!$('back').hidden",()=>Account.Visible);
                await UI.ExecuteScriptAsync("$('back').click()");
                await Wait("$('back').hidden",()=>!Account.Visible);
            }
            await UI.ExecuteScriptAsync("$('settings13').click()");
            await Wait("$('prefs13').open&&!$('prefs13').classList.contains('first13')",()=>(bool)Get(keys,"Dialog"));
            await UI.ExecuteScriptAsync("$('cancel13').click()");
            await Wait("!$('prefs13').open",()=>!(bool)Get(keys,"Dialog"));
            var restored=Activator.CreateInstance(Lib.GetType("PlayerKeys"),true);
            Check(!(bool)Get(restored,"First")&&((string[])Get(restored,"Labels"))[0]==menu,
                  "manual settings reopen and persisted binding on restart");
            Call(host,"StopSite");
        }
    }

    [STAThread]static void Main(){
        Console.OutputEncoding=Encoding.UTF8;
        Application.EnableVisualStyles();
        using(var control=new Control()){
            _=control.Handle;
            EventHandler run=null;
            run=async (o,e)=>{
                Application.Idle-=run;
                try{
                    CoreWebView2Environment.SetLoaderDllFolderPath(Environment.CurrentDirectory);
                    await Run(false);
                    await Run(true);
                }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
                finally{Application.ExitThread();}
            };
            Application.Idle+=run;
            Application.Run();
        }
    }
}
