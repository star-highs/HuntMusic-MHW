using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

internal partial class MusicSite {
    // A hidden top-level WinForms window can keep Chromium's animation clock
    // running. This signal belongs only to our HTML view, never to account views.
    int panel141=-1;
    int ack141,display141=-1;
    void Branch141(int state){
        if(Perf141.Enabled&&display141!=state){
            display141=state;Perf141.Mark("branch",0,state);
        }
    }
    void MirrorState141(bool nativeBars=false){
        if(host10!=null||shutting33||IsDisposed)return;
        int state=closing31||!Visible?0:nativeBars?2:1;
        if(state==panel141||ui==null||ui.IsDisposed||!html27)return;
        panel141=state;
        Perf141.Mark("display",0,state);
        SendPacket10(state==0?"{\"mirror141\":0}":state==2?"{\"mirror141\":2}":"{\"mirror141\":1}");
    }

    int nextProcess141,lightWidth142,lightHeight142;
    void RecordSize142(int width,int height){
        if(!Light142.Enabled||width==lightWidth142&&height==lightHeight142)return;
        lightWidth142=width;lightHeight142=height;
        Light142.Mark("size",0,width,height);
    }
    void Sample141(){
        if(!Perf141.Enabled)return;
        Perf141.ThreadTime();
        int now=Environment.TickCount;
        if(nextProcess141!=0&&unchecked(now-nextProcess141)<0)return;
        nextProcess141=unchecked(now+(Perf141.Detailed?5000:15000));
        long t=Perf141.Start;
        try{
            var browsers=new HashSet<uint>();
            var children=new HashSet<int>();
            void Group(WebView2 view){
                if(view==null||view.IsDisposed)return;
                var c=view.CoreWebView2;
                if(c==null||!browsers.Add(c.BrowserProcessId))return;
                foreach(var item in c.Environment.GetProcessInfos()){
                    int pid=item.ProcessId;
                    if(pid>0)children.Add(item.Kind==CoreWebView2ProcessKind.Gpu?-pid:pid);
                }
            }
            Group(ui);Group(web);Group(player);Group(spare23);Group(accountPage);
            foreach(var s in services10){Group(s.web);Group(s.player);Group(s.spare23);Group(s.accountPage);}
            var ids=new int[children.Count];children.CopyTo(ids);
            Perf141.WebViews(ids);
            Perf141.Mark("web_probe",t,browsers.Count,children.Count);
        }catch{} // A closed or unsupported environment is never a playback error.
    }
    // There can be just one capture in flight. Do not reuse its target after
    // closing the window. Wipe the other buffers before retaining their capacity.
    static MemoryStream Recycle141(MemoryStream frame){
        if(frame==null||frame.Capacity>1024*1024)return null;
        if(frame.Length!=0)Array.Clear(frame.GetBuffer(),0,frame.Capacity);
        frame.SetLength(0);
        return frame;
    }

    // Only queue retargeting on the spare QQ view is coalesced. A click on a
    // track always enters QPlay immediately, even during the short quiet period.
    string wanted141="";
    int warmAt141;
    bool Retarget141(string id,int now){
        bool recent=matched&&(spare23!=null||wanted141!="")&&(uint)(now-warmAt141)<260u;
        CancelWarm23();
        wanted141=id;
        warmAt141=now;
        return recent;
    }
}
