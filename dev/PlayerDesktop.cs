using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal sealed class DesktopPipe : IDisposable {
    internal sealed class Local { public string local7; public SongLyrics.Packet packet; }
    Process process;
    const string Lost="{\"desktop7\":{\"state\":\"missing\"}}";
    public void Start(Form owner,Action<string> post,SongLyrics lyrics){
        if(process!=null)return;
        try {
            var path=Path.Combine(Path.GetDirectoryName(typeof(DesktopPipe).Assembly.Location),"HuntMusicDesktop.exe");
            var p=new Process{StartInfo=new ProcessStartInfo(path){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8
            }};
            p.OutputDataReceived+=(o,e)=>{
                string line=e.Data;
                bool local=line!=null&&line.StartsWith("{\"local7\":");
                // One track transition may include a bounded SMTC JPEG and its 96px HUD PNG.
                if(local?line.Length>380000:line!=null&&(!line.StartsWith("{\"desktop7\":")||line.Length>400000))return;
                try{owner.BeginInvoke((Action)(()=>{
                    if(process!=p)return;
                    if(local){
                        try{
                            var data=new JavaScriptSerializer().Deserialize<Local>(line);
                            lyrics?.DesktopText(data.local7,data.packet);
                        }catch{}
                        return;
                    }
                    if(line==null)Dispose();
                    post(line??Lost);
                }));}catch{}
            };
            process=p;p.Start();p.BeginOutputReadLine();
            Perf141.Desktop141(p,true);
        }catch{Dispose();post(Lost);}
    }
    public void Dispose(){
        var p=process;process=null;
        Perf141.Desktop141(p,false);
        try{p?.StandardInput.Close();}catch{}
        try{p?.Dispose();}catch{}
    }
}
