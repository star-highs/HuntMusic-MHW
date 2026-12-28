using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;

// Each service has a single WebView, including when first opened by a
// cross-source request. Switching tabs must not change an in-flight request.
internal partial class MusicSite {
    int wishEpoch, searches;

    async Task<WebView2> SourceView(bool video){
        if(!CanUse10)return null;
        var service=Service10(video?"bi":"ne");
        await service.EnsureLibrary10();
        var watch=Stopwatch.StartNew();
        while(CanUse10&&service.online&&!service.navigated&&watch.ElapsedMilliseconds<8000)
            await Task.Delay(40);
        var v=service.web;
        var origin=video?"www.bilibili.com":"music.163.com";
        return CanUse10&&service.online&&!service.leaving&&v!=null&&!v.IsDisposed&&
               v.Source?.Scheme=="https"&&v.Source.IsDefaultPort&&v.Source.Host==origin?v:null;
    }

    async Task<string> SourceRun(bool video,string command){
        var v=await SourceView(video);
        if(v==null||v.IsDisposed)return null;
        var origin=video?"https://www.bilibili.com":"https://music.163.com";
        var service=Service10(video?"bi":"ne");
        var guard="location.origin==="+js.Serialize(origin);
        var arg=js.Serialize(command);
        var reply=await v.ExecuteScriptAsync(guard+"?(window.__huntRun8?window.__huntRun8("+arg+"):'init8'):null");
        if(reply!="\"init8\""||v.IsDisposed||v!=service.web||!CanUse10)return reply;
        return await v.ExecuteScriptAsync(guard+"?(window.__huntRun8="+service.bridge+")("+arg+"):null");
    }

    sealed class WishRequest { public int n; public string query,source; }
    async Task<IList> Candidates(bool video,string query,int epoch){
        var key="W"+(++liveSerial);
        var watch=Stopwatch.StartNew();
        bool current()=>epoch==wishEpoch&&CanUse10;
        try{
            var ask="ask:"+key+":find:"+Uri.EscapeDataString(query);
            while(current()&&await SourceRun(video,ask)!="true"){
                if(watch.ElapsedMilliseconds>5500)return null;
                await Task.Delay(250);
            }
            while(current()&&watch.ElapsedMilliseconds<11500){
                await Task.Delay(watch.ElapsedMilliseconds<1200?45:160);
                if(!current())return null;
                string data=await SourceRun(video,"got:"+key);
                if(data==null||!data.StartsWith("{"))continue;
                var reply=js.DeserializeObject(data) as IDictionary;
                return reply?["rows"] as IList;
            }
        }catch{}
        return null;
    }

    // Apply a deadline per service. A stalled profile or search never holds
    // the other service's results indefinitely, including after a tab change.
    async Task<IList> TimedCandidates(bool video,string query,int epoch){
        var work=Candidates(video,query,epoch);
        return await Task.WhenAny(work,Task.Delay(12000))==work?await work:null;
    }

    async Task RequestWish(string data){
        if(!CanUse10||data.Length>1100)return;
        var r=js.Deserialize<WishRequest>(data);
        if(r==null||r.n<=0||string.IsNullOrWhiteSpace(r.query)||r.query.Length>100||
            !(r.source==""||r.source=="bili"||r.source=="cloud"))return;
        int epoch=wishEpoch;
        if(searches>=3){
            Post(js.Serialize(new {wish9=new {r.n,busy=true}}));
            return;
        }
        searches++;
        try{
            var cloud=r.source=="bili"?null:TimedCandidates(false,r.query,epoch);
            var video=r.source=="cloud"?null:TimedCandidates(true,r.query,epoch);
            var rows=new List<object>();
            var failed=new List<string>();
            if(cloud!=null){
                var a=await cloud;
                if(a==null)failed.Add("网易云");else foreach(var t in a)rows.Add(t);
            }
            if(video!=null){
                var b=await video;
                if(b==null)failed.Add("B 站");else foreach(var t in b)rows.Add(t);
            }
            if(CanUse10&&epoch==wishEpoch)Post(js.Serialize(new {wish9=new {r.n,rows,failed}}));
        }finally{searches--;}
    }
}
