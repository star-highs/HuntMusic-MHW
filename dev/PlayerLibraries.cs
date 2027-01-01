using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// A single visible MusicSite owns the local HTML, player, sound route, HUD and
// lyrics. Other services only need the original account/bridge state. Their
// login views are children of the same window, never independent player UIs.
internal partial class MusicSite {
    readonly MusicSite host10;
    readonly List<MusicSite> services10=new List<MusicSite>(2);
    MusicSite front10, owner10;
    Task opening10;
    bool relayStarted10;
    int relayBrowser10, pollUntil10, lastPoll10;
    int playbackTicket10,bindEpoch10;
    MusicSite Root10 => host10??this;
    internal MusicSite Catalog10 => Root10.front10??Root10;
    MusicSite Audio10 => Root10.owner10??Root10;
    bool Viewing10 => this==Catalog10;
    bool Playing10 => this==Audio10;
    bool CanUse10 => !Root10.shutting33&&!Root10.IsDisposed&&Root10.online&&!Root10.desktopKeys5;
    internal bool CanReadSources10 => CanUse10;
    internal bool Ready => Catalog10.AccountReady10;
    string Tag10 => qq?"qq":bili?"bi":"ne";
    static string Preference10(string tag)=>tag=="qq"?"qq":tag=="bi"?"bili":"netease";

    MusicSite(MusicSite root,string tag) {
        host10=root;
        qq=tag=="qq";
        bili=tag=="bi";
        Lyrics=root.Lyrics;
        level=savedVolume=root.level;
        info=new Label();
    }

    MusicSite Service10(string tag){
        var host=Root10;
        if(tag==host.Tag10)return host;
        var other=host.services10.Find(s=>s.Tag10==tag);
        if(other!=null)return other;
        other=new MusicSite(host,tag);
        host.services10.Add(other);
        return other;
    }

    Task EnsureLibrary10(){
        if(online||shutting33||IsDisposed)return Task.CompletedTask;
        return opening10??(opening10=OpenLibrary10());
    }

    async Task OpenLibrary10(){
        try{
            string marker=Path.Combine(Paths16.Base,qq?"profile-qq.txt":bili?"profile-bili.txt":"profile.txt");
            string profile="WebView";
            try{if(File.ReadAllText(marker).Trim()=="WebView-2")profile+="-2";}catch{}
            string folder=Path.Combine(Paths16.Base,(qq?"QQ-":bili?"BILI-":"")+profile);
            bridge=Read(qq?"qq20":bili?"bili":"bridge");
            var env=await CoreWebView2Environment.CreateAsync(null,folder,
                new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            if(shutting33||IsDisposed||Root10.shutting33)return;
            await PrepareLibrary10(env);
            if(Viewing10)Sync();
        }catch{
            if(!shutting33&&!IsDisposed)LibraryFailed10();
        }
    }

    void LibraryFailed10(){
        if(shutting33||IsDisposed)return;
        if(qq){ReleaseAccount();StopQQ();}
        var old=web;
        web=null;online=false;opening10=null;failed=false;request++;songSerial++;
        try{old?.Dispose();}catch{}
        Gate("retry");
    }

    void RestoreCatalog10(CoreWebView2 stopped){
        // A renderer for the startup account can exit while playback and
        // the panel are healthy. Re-navigate that view without ResetViews().
        if(shutting33||failed||IsDisposed||!online||web==null||web.IsDisposed)return;
        try{
            if(web.CoreWebView2==stopped)BeginCheck();
        }catch{Gate("retry");}
    }

    void CloseLibraries10(){
        if(host10!=null)return;
        CancelBlock143();wishEpoch++;
        front10=owner10=null;
        foreach(var service in services10){
            service.shutting33=service.leaving=true;
            service.online=false;service.request++;service.songSerial++;
            try{
                Silence33(service.web);
                if(service.qq){service.ReleaseAccount();service.StopQQ();}
                service.web?.Dispose();service.audioHost34.Dispose();
                service.pump.Dispose();service.info.Dispose();
            }catch{}
            service.Dispose();
        }
        services10.Clear();
    }

    // Cold tabs are initialized lazily with their own login profile. Returning
    // to an already loaded tab requires no navigation, reload or login reset.
    void SwitchLibrary10(string tag){
        var old=Catalog10;
        if(old.Tag10==tag||old.privateDisplay||desktopKeys5||shutting33||!online)return;
        if(old.web?.Visible==true)old.View(false);
        var next=front10=Service10(tag);
        SendPacket10(js.Serialize(new {library10=tag}));
        dirty=true;
        try{File.WriteAllText(Pick,Preference10(tag));}catch{}
        if(owner10==null)Offset10();
        next.SendGate();
        if(!next.online){
            if(next.access!="retry")_ = next.EnsureLibrary10();
            return;
        }
        if(next.access=="login"||next.signing)next.View(true);
        Fit();
        next.Prompt10();
        if(next.qq&&next.accountPage!=null)next.ReplayAccount10();
    }

    async void ReplayAccount10(){
        try{
            int epoch=acEpoch;
            string json=await AccountRun("sync");
            if(epoch==acEpoch&&Viewing10&&AccountReady10&&json?.StartsWith("{")==true)PostCatalog10(json);
        }catch{}
    }

    void Offset10(){
        Lyrics.advance24=LoadOffset24();
        Post(js.Serialize(new {offset10=Lyrics.advance24}));
    }

    void SelectTrack10(string tag,int ticket){
        bindEpoch10++;
        var prior=Audio10;
        var next=Service10(tag);
        playbackTicket10=ticket;
        if(prior!=next){
            if(prior.webSelected||prior.qq&&prior.player!=null)prior.Dispatch10("pauseweb",null);
            prior.webSelected=false;
        }
        bool changed=owner10!=next;
        owner10=next;
        ResetMeter13();
        if(changed)Offset10();
        ApplyMute();
        if(relay)RelayGain();
        FollowAudio10();
    }

    // A cloud request from the video tab can be the first use of this
    // profile. Only check the existing login here. GateTick is responsible
    // for interactive sign-in, and runs exclusively for the visible tab.
    async Task<bool> CloudReady10(){
        if(qq||bili||!CanUse10)return false;
        if(AccountReady10)return true;
        if(leaving||access!="checking")return false;
        try{
            await EnsureLibrary10();
            var session=web;
            var watch=Stopwatch.StartNew();
            while(CanUse10&&online&&!leaving&&session==web&&access=="checking"&&watch.ElapsedMilliseconds<4500){
                if(navigated&&session?.Source?.Host=="music.163.com"&&session.Source.Scheme=="https"&&session.Source.IsDefaultPort){
                    var state=await Run("state");
                    if(!CanUse10||session!=web||leaving||access!="checking")break;
                    if(state=="true"){
                        Gate("ready");
                        break;
                    }
                    if(state=="false"&&watch.ElapsedMilliseconds>750)break;
                }
                await Task.Delay(100);
            }
            return CanUse10&&session==web&&AccountReady10;
        }catch{return false;}
    }

    async void BindCloud10(string cmd,int token,Action dismiss){
        int epoch=++bindEpoch10;
        var audio=Audio10;
        bool ready=await audio.CloudReady10();
        if(epoch!=bindEpoch10||token!=playbackTicket10||audio!=Audio10||!CanUse10)return;
        if(ready)audio.Dispatch10(cmd,dismiss);
        else Post(js.Serialize(new {fail20=token,notice="请先登录网易云，或改选其他版本"}));
    }

    async Task BeginOfficial(string cmd){
        var parts=cmd.Split(':');
        if(parts.Length!=5||!int.TryParse(parts[1],out int token)||!int.TryParse(parts[2],out int volume)||
           !Regex.IsMatch(parts[4],"^[0-9]{1,15}$"))return;
        int ticket=++songSerial;
        bool Current()=>CanUse10&&Playing10&&ticket==songSerial&&token==Root10.playbackTicket10;
        string reason="账号播放器暂未就绪";
        try{
            webSelected=true;
            Root10.FollowAudio10();
            Root10.SetVolume(volume);
            string mode=parts[3]=="one"?"one":"order";
            if(await Run("prepare:"+token+":"+WebLevel+":"+mode)=="true"&&Current()){
                reason="账号音源暂时不可用";
                string song="song:"+parts[4]+":"+token;
                var watch=Stopwatch.StartNew();
                bool checking=false;
                string result=await Run(song);
                while((result=="\"wait\""||result=="\"loading\"")&&watch.ElapsedMilliseconds<7700&&Current()){
                    checking|=result=="\"wait\"";
                    await Task.Delay(240);
                    if(!Current())return;
                    result=await Run(checking?"check"+song:song);
                }
                if(result=="\"login\"")reason="请确认网易云登录状态";
                if(result=="\"blocked\"")reason="网易云官网未开放此曲播放";
                if(result=="true"){
                    // The click can open a dialog or silently do nothing.
                    // Confirm progress without consuming the regular UI pulse
                    // and without ever clicking a second time.
                    reason="网易云官网未开始播放";
                    long until=Math.Min(14000,watch.ElapsedMilliseconds+6000);
                    while(Current()&&watch.ElapsedMilliseconds<until){
                        await Task.Delay(240);
                        if(!Current())return;
                        var state=await Run("confirm143:"+parts[4]+":"+token);
                        if(state=="true")return;
                        if(state=="\"login\""){reason="请确认网易云登录状态";break;}
                        if(state!="\"wait\"")break;
                    }
                }
            }
        }catch{}
        if(!Current())return;
        // An unsuccessful prepare never sets a pulse sequence. Report failure
        // now, without waiting for a matching progress packet that cannot arrive.
        webSelected=false;
        ApplyMute();
        Root10.FollowAudio10();
        Post(js.Serialize(new {fail20=token,notice=reason}));
        try{await Run("pauseweb");}catch{}
    }

    // The process loopback endpoint follows the engine actually producing
    // sound. Browsing a different profile never changes that endpoint.
    int AudioBrowser10(){
        var s=Audio10;
        var v=s.qq?(s.player!=null&&!s.player.IsDisposed?s.player:s.web):s.webSelected?s.web:ui;
        return (int)(v?.CoreWebView2?.BrowserProcessId??0);
    }
    void FollowAudio10(){
        if(relay&&!connecting23&&!shutting33&&AudioBrowser10()>0&&AudioBrowser10()!=relayBrowser10)
            _=Switch23(true,false);
    }
    async Task OutputLevel10(){
        bool cast=relay;
        await ui.ExecuteScriptAsync("window.cast22="+(cast?"true":"false")+";adjust(engine);window.syncEcho13?.()");
        var s=Audio10;
        if(s.qq){if(s.matched)await s.PlayerRun("vol:"+s.QQLevel+s.QFlag13);}
        else if(s.webSelected)await s.Run("vol:"+s.WebLevel);
    }

    // WebView2 may serialize "artist" or "avatar" before "ready". Route by
    // the known producer, never by the first property of a JS sync result.
    void PostCatalog10(string json){
        var root=Root10;
        if(shutting33||root.shutting33||root.IsDisposed||string.IsNullOrEmpty(json))return;
        if(!Viewing10){
            if(!Playing10&&!json.Contains("\"page\":")&&!json.Contains("\"resetAccount\":")&&
               !json.Contains("\"hearts38\":{"))return;
            json="{\"background10\":\""+Tag10+"\",\"packet10\":"+json+"}";
        }
        root.SendPacket10(json);
    }
    // Host notices, player pulses and catalog requests share one UI channel.
    void Post(string json){
        var root=Root10;
        if(shutting33||root.shutting33||root.IsDisposed||string.IsNullOrEmpty(json))return;
        if(!Viewing10){
            if(json.StartsWith("{\"access17\"")||json.StartsWith("{\"panel\"")||
               json.StartsWith("{\"rights24\"")||json.StartsWith("{\"done24\"")||
               json.StartsWith("{\"linked21\"")||json.StartsWith("{\"unlinked\""))return;
            if(json.StartsWith("{\"page\"")||json.StartsWith("{\"resetAccount\"")){
                PostCatalog10(json);return;
            }else if(host10!=null&&!Playing10&&!json.StartsWith("{\"pulse\""))return;
        }
        root.SendPacket10(json);
    }

    void Prompt10(){
        pollUntil10=unchecked(Environment.TickCount+3200);
        lastPoll10=unchecked(Environment.TickCount-1000);
        Sync();
    }

    void Tick10(){
        if(shutting33||!online)return;
        if(!Visible)Post("{\"tick5\":true}");
        if(desktopKeys5)return;
        Meter23();
        var current=Catalog10;
        var audio=Audio10;
        current.Poll10();
        if(current!=this)PollBackground10();
        foreach(var service in services10)if(service!=current)service.PollBackground10();
        int interval=audio.qq&&audio.webSelected?105:current.access!="ready"?(current.qq?110:190):current.PagePending10?85:150;
        if(pump.Interval!=interval)pump.Interval=interval;
    }
    bool PagePending10 => unchecked(pollUntil10-Environment.TickCount)>0;
    void PollBackground10(){
        if(access=="ready"&&(webSelected||biliMore||PagePending10))Poll10();
    }
    void Poll10(){
        if(!online||busy||leaving||shutting33)return;
        int now=Environment.TickCount;
        if(!webSelected&&access=="ready"&&!biliMore&&!PagePending10&&
            (uint)(now-lastPoll10)<550u)return;
        lastPoll10=now;
        Sync();
    }

    void Command(string cmd,Action dismiss){
        if(shutting33||IsDisposed||string.IsNullOrEmpty(cmd))return;
        if((cmd=="list:history"||cmd=="list:historyMore"||cmd=="list:later")&&
           (Root10.desktopKeys5||!Catalog10.bili||!Catalog10.AccountReady10))return;
        if(host10!=null){if(Viewing10)Dispatch10(cmd,dismiss);return;}
        if(cmd.StartsWith("cloudStop143:",StringComparison.Ordinal)){
            CancelBlock143(cmd.Substring("cloudStop143:".Length));return;
        }
        if(cmd.StartsWith("cloudNote143:",StringComparison.Ordinal)){
            LogBuffer143(cmd.Substring("cloudNote143:".Length));return;
        }
        if(cmd=="switch"||cmd=="logout"||cmd=="watch7:on")CancelBlock143();
        if(cmd=="pauseweb"||cmd=="watch7:on"||cmd=="logout"||cmd=="switch")bindEpoch10++;
        if(cmd.StartsWith("platform:",StringComparison.Ordinal)){
            if(cmd=="platform:qq"||cmd=="platform:bili"||cmd=="platform:netease")
                SwitchLibrary10(cmd=="platform:qq"?"qq":cmd=="platform:bili"?"bi":"ne");
            return;
        }
        if(cmd.StartsWith("track10:",StringComparison.Ordinal)){
            var f=cmd.Split(':');
            if(!desktopKeys5&&f.Length==3&&(f[1]=="qq"||f[1]=="ne"||f[1]=="bi")&&
                int.TryParse(f[2],out int token)&&token>0)SelectTrack10(f[1],token);
            return;
        }
        if(desktopKeys5){Dispatch10(cmd,dismiss);return;}
        var catalog=Catalog10;
        if(cmd=="connect17"&&!catalog.online&&catalog.host10!=null){
            catalog.Gate("checking");_ = catalog.EnsureLibrary10();return;
        }
        if(cmd.StartsWith("vol:")){
            if(int.TryParse(cmd.Substring(4),out int value)){
                SetVolume(value);
                if(Audio10.webSelected)Audio10.Dispatch10(cmd,dismiss);
            }
            return;
        }
        if(cmd=="play"||cmd=="pauseweb"||cmd.StartsWith("seek:")||cmd.StartsWith("mode:")||
           cmd.StartsWith("bind:")||cmd.StartsWith("qnext34:")){
            var audio=Audio10;
            if(cmd.StartsWith("bind:")){
                var binding=cmd.Split(':');
                if(binding.Length!=5||!int.TryParse(binding[1],out int token)||token!=playbackTicket10)return;
                if(!audio.qq&&!audio.bili&&!audio.AccountReady10){
                    BindCloud10(cmd,token,dismiss);return;
                }
                if(!audio.online||audio.access!="ready"&&!audio.bili){
                    Post(js.Serialize(new {fail20=token,notice="请在对应平台登录后重试，或改选其他版本"}));
                    return;
                }
            }
            if(cmd=="pauseweb"&&!audio.webSelected&&(!audio.qq||audio.player==null))return;
            audio.Dispatch10(cmd,dismiss);
            return;
        }
        if(cmd=="home"||cmd=="daily"||cmd=="mine"||cmd=="login"||cmd=="charts"||
            cmd.StartsWith("search:")||cmd.StartsWith("list:")){
            catalog.pollUntil10=unchecked(Environment.TickCount+3200);
            catalog.Dispatch10(cmd,dismiss);
            return;
        }
        if(cmd=="switch"||cmd=="logout"||cmd=="back"||cmd=="qqLogin"||cmd=="connect17"||
           cmd=="qqPage"||cmd=="getKey22"||cmd=="link21"||cmd.StartsWith("fees24:")||
           cmd.StartsWith("qroute23:")||cmd.StartsWith("qwarm23:")||cmd.StartsWith("like38:")||
           cmd.StartsWith("likes38:")){
            if(cmd=="switch"||cmd=="logout")wishEpoch++;
            if(cmd.StartsWith("like38:")||cmd.StartsWith("likes38:"))
                catalog.pollUntil10=unchecked(Environment.TickCount+3200);
            catalog.Dispatch10(cmd,dismiss);
            return;
        }
        Dispatch10(cmd,dismiss);
    }
}
