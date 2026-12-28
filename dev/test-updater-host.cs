// Opt-in integration probe for the public stable channel. Do not call install.
// The helper validates the host process name and path before its first message.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

internal static class UpdaterHostProbe {
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static void Set(object owner,string name,object value)=>
        (owner as Type??owner.GetType()).GetField(name,All).SetValue(owner is Type?null:owner,value);

    static async Task<int> Probe(){
        string root=Environment.CurrentDirectory;
        string mod=Path.Combine(root,@"nativePC\HuntMusicMod");
        string state=Path.Combine(root,"MockProfile");
        Directory.CreateDirectory(state);
        var dll=Assembly.LoadFrom(Path.Combine(mod,"HuntMusicPlayer.dll"));
        var site=dll.GetType("MusicSite",true);
        Set(dll.GetType("Paths16",true),"current",state);
        if(!string.Equals((string)site.GetField("updateRoot",All).GetValue(null),root,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Updater path");
        CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(mod,@"runtimes\win-x64\native"));
        var messages=new List<string>();
        using(var host=(Form)Activator.CreateInstance(site,new object[]{(Action)(()=>{})})){
            // Use the actual WinForms message pump and local panel, with account
            // startup suppressed. No official service, cookie or media session.
            Set(host,"starting",true);
            host.SetBounds(-25000,-25000,1024,576);
            host.Opacity=0;
            host.Show();
            var ui=new WebView2{Dock=DockStyle.Fill};
            host.Controls.Add(ui);ui.BringToFront();_=ui.Handle;
            var options=new CoreWebView2EnvironmentOptions("--disable-background-networking");
            var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(state,"WebView"),options);
            await ui.EnsureCoreWebView2Async(env);
            Set(host,"ui",ui);
            var core=ui.CoreWebView2;
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(o,e)=>{
                if(e.Request.Uri.StartsWith("http",StringComparison.OrdinalIgnoreCase))
                    e.Response=env.CreateWebResourceResponse(null,403,"Offline","");
            };
            var ready=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            core.WebMessageReceived+=(o,e)=>{
                string s=e.TryGetWebMessageAsString();
                if(s=="ready")ready.TrySetResult(true);
                else if(s=="checking"||s=="private"||s=="network"||s=="limited"||s=="error"||s=="invalid"||s=="available"||s=="latest")
                    messages.Add(s);
            };
            ui.NavigateToString(@"<!doctype html><script>
              window.chrome.webview.addEventListener('message',e=>{
                if(e.data.update13)window.chrome.webview.postMessage(e.data.update13.state)
              });
              window.chrome.webview.postMessage('ready')
            </script>");
            if(await Task.WhenAny(ready.Task,Task.Delay(12000))!=ready.Task)throw new TimeoutException("Panel");
            Set(host,"html27",true);
            await Task.Run(()=>site.GetMethod("StartUpdate",All).Invoke(host,new object[]{"check"}));
            var clock=Stopwatch.StartNew();
            while(messages.Count<2&&clock.ElapsedMilliseconds<2000)await Task.Delay(30);
            site.GetMethod("StopSite",All).Invoke(host,null);
        }
        Console.WriteLine("Updater status "+string.Join(" -> ",messages));
        if(Directory.Exists(Path.Combine(root,".HuntMusicUpdates")))
            throw new InvalidDataException("Check must not create installation work");
        if(messages.Count!=2||messages[0]!="checking")return 1;
        if(messages[1]=="network")return 2;
        if(messages[1]=="limited")return 3;
        if(messages[1]!="latest"&&messages[1]!="available")return 1;
        Console.WriteLine("PASS anonymous release check, native status delivery and no installation");
        return 0;
    }

    [STAThread]static int Main(){
        Application.EnableVisualStyles();
        int result=1;
        using(var ctl=new Control()){
            _=ctl.Handle;
            EventHandler run=null;
            run=async (o,e)=>{
                Application.Idle-=run;
                try{result=await Probe();}
                catch(Exception ex){Console.WriteLine("Probe failed "+ex.GetBaseException().GetType().Name);}
                finally{Application.ExitThread();}
            };
            Application.Idle+=run;
            Application.Run();
        }
        return result;
    }
}
