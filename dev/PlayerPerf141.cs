using System;
using System.IO;

internal partial class MusicSite {
    // A hidden top-level WinForms window can keep Chromium's animation clock
    // running. This signal belongs only to our HTML view, never to account views.
    int panel141=-1;
    void MirrorState141(bool nativeBars=false){
        if(host10!=null||shutting33||IsDisposed)return;
        int state=closing31||!Visible?0:nativeBars?2:1;
        if(state==panel141||ui==null||ui.IsDisposed||!html27)return;
        panel141=state;
        SendPacket10(state==0?"{\"mirror141\":0}":state==2?"{\"mirror141\":2}":"{\"mirror141\":1}");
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
