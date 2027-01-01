using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

// The official tab obtains playback metadata for its own signed-in account.
// Signed URLs stay in the host, scoped to the requesting media element.
internal partial class MusicSite {
    static int CloudRate143(int bits) {
        // A file's measured average can differ by a few bits/s from its nominal
        // MP3 rate. Accept only values rounding to a supported whole kbps.
        if(bits<127500||bits>=320500)return 0;
        int nominal=(bits+500)/1000;
        return nominal==320||nominal==256||nominal==192||nominal==128?nominal:0;
    }

    static Uri SecureMedia143(string value) {
        if(!Uri.TryCreate(value,UriKind.Absolute,out var src)||
           (src.Scheme!="https"&&src.Scheme!="http")||!src.IsDefaultPort||
           src.UserInfo.Length!=0||!src.Host.EndsWith(".music.126.net",StringComparison.OrdinalIgnoreCase))
            return null;
        return new UriBuilder(src){Scheme="https",Port=-1}.Uri;
    }

    internal static Uri ValidateSource37(string id,string json) {
        var url=ValidateSource142(id,json,out int kbps);
        return kbps==320?url:null;
    }

    sealed class CloudLink143:Tuple<Uri,int>{
        internal readonly long ms;
        internal CloudLink143(Uri uri,int rate,long duration):base(uri,rate){ms=duration;}
    }

    static Uri ValidateSource142(string id,string json,out int kbps) {
        return ParseMediaLink143(id,json,out kbps,out _);
    }
    static Uri ParseMediaLink143(string id,string json,out int kbps,out long ms) {
        kbps=0;ms=0;
        if(string.IsNullOrEmpty(json)||json.Length>16384||string.IsNullOrEmpty(id)||
           !Regex.IsMatch(id,@"\A[1-9]\d{0,14}\z"))return null;
        Source37 s;
        try{s=new JavaScriptSerializer().Deserialize<Source37>(json);}
        catch(Exception e)when(e is ArgumentException||e is InvalidOperationException||
                                 e is FormatException||e is OverflowException){return null;}
        // WebView2 serializes large numeric IDs as, for example, 3000000001.0.
        // Decimal accepts both wire forms and still compares the exact ID.
        if(s==null||s.code!=200||s.freeTrialInfo!=null||s.time<=0||
           !decimal.TryParse(id,NumberStyles.None,CultureInfo.InvariantCulture,out var expected)||
           s.id!=expected)return null;
        int rate=CloudRate143(s.br);
        var uri=SecureMedia143(s.url);
        if(rate==0||uri==null)return null;
        if(!string.IsNullOrEmpty(s.type)&&!String.Equals(s.type,"mp3",StringComparison.OrdinalIgnoreCase))return null;
        if(!string.IsNullOrEmpty(s.encodeType)&&!String.Equals(s.encodeType,"mp3",StringComparison.OrdinalIgnoreCase))return null;
        if(string.IsNullOrEmpty(s.type)&&string.IsNullOrEmpty(s.encodeType)&&
           !uri.AbsolutePath.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase))return null;
        kbps=rate;ms=s.time;
        return uri;
    }

    // Each Audio gets a new nonce even when the listener retries the same
    // track. Chromium may issue several range requests for the same nonce.
    // Coalesce those only. No disk cache, shared login or background timer.
    sealed class MediaMemo143 {
        internal int epoch,start;
        internal Task<Tuple<Uri,int>> response;
    }
    readonly Dictionary<string,MediaMemo143> loaded143=new Dictionary<string,MediaMemo143>();
    async Task<Tuple<Uri,int>> CloudAddress143(string id,string load,bool standard) {
        int epoch=wishEpoch,now=Environment.TickCount;
        if(load==null)return await ResolveCloud143(id,standard,true,epoch);
        string key=id+":"+load+(standard?":s":":h");
        if(loaded143.TryGetValue(key,out var hit)&&hit.epoch==epoch&&
           unchecked((uint)(now-hit.start))<60000u)return await hit.response;
        if(loaded143.Count>=8){
            var oldest=loaded143.OrderByDescending(k=>unchecked((uint)(now-k.Value.start))).First();
            loaded143.Remove(oldest.Key);
        }
        var item=new MediaMemo143{epoch=epoch,start=now,response=ResolveCloud143(id,standard,false,epoch)};
        loaded143[key]=item;
        try {return await item.response;}
        finally {
            if((item.response.Status!=TaskStatus.RanToCompletion||item.response.Result?.Item1==null||
                epoch!=wishEpoch)&&loaded143.TryGetValue(key,out var current)&&item==current)loaded143.Remove(key);
        }
    }

    async Task<Tuple<Uri,int>> ResolveCloud143(string id,bool standard,bool echo,int epoch) {
        var source=await AccountSource143(id,standard);
        if(!CanUse10||epoch!=wishEpoch)return null;
        if(source!=null)return source;
        // The UI retries through the same account at standard quality. Only
        // fall back to the legacy public URL for a missing account response.
        if(!standard&&!echo)return null;
        var req=(HttpWebRequest)WebRequest.Create("https://music.163.com/song/media/outer/url?id="+id+".mp3");
        req.UserAgent="HuntMusic/0.10";
        req.AllowAutoRedirect=false;
        using(var ct=new CancellationTokenSource(4200))
        using(ct.Token.Register(req.Abort))
        using(var reply=await req.GetResponseAsync()) {
            if(!CanUse10||epoch!=wishEpoch)return null;
            return Tuple.Create(SecureMedia143(reply.Headers["Location"]),0);
        }
    }
}
