using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

// Only the player can request these blocks. It supplies an ID and a byte
// interval, never a URL, headers or credentials. Fetches are bound to the
// same verified account response as the normal media element.
internal partial class MusicSite {
    const int CloudMax143 = 256*1024*1024;
    const int BlockMax143 = 256*1024;
    const string Cors143 = "Access-Control-Allow-Origin: *\r\nCache-Control: no-store";
    static readonly Regex BlockQuery143 = new Regex(
        @"\A\?hm142=([1-9][0-9]{0,15})(&standard)?&part=([0-9]{1,9})&n=([1-9][0-9]{0,5})\z");
    static readonly Regex ContentRange143 = new Regex(
        @"\Abytes ([0-9]{1,9})-([0-9]{1,9})/([0-9]{1,9})\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    CancellationTokenSource block143;
    string currentLoad143;

    void CancelBlock143(string load=null) {
        if(block143==null || load!=null && currentLoad143!=load)return;
        var pending=block143;
        block143=null;
        currentLoad143=null;
        pending.Cancel();
    }

    sealed class AudioBlock143 {
        internal int total;
        internal byte[] bytes;
    }
    static bool ValidBlock143(string range,long length,int start,int count,out int total){
        total=0;
        var m=ContentRange143.Match(range??"");
        if(!m.Success||start<0||count<1||count>BlockMax143)return false;
        int end=int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
        int size=int.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture);
        if(size<=start||size>CloudMax143||
           int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture)!=start||
           end!=Math.Min(size-1,start+count-1)||end<start||
           (length!=-1&&length!=end-start+1))return false;
        total=size;return true;
    }
    static async Task<AudioBlock143> ReadBlock143(Uri address,int offset,int count,CancellationToken cancel){
        if(address==null||address.Scheme!="https"||address!=SecureMedia143(address.AbsoluteUri)||
           offset<0||offset>=CloudMax143||count<1||count>BlockMax143)return null;
        cancel.ThrowIfCancellationRequested();
        var req=(HttpWebRequest)WebRequest.Create(address);
        req.AllowAutoRedirect=false;
        req.UserAgent="HuntMusic/"+ReleaseInfo.Current;
        req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        req.AddRange(offset,offset+count-1);
        using(cancel.Register(req.Abort)){
            HttpWebResponse response;
            try {response=(HttpWebResponse)await req.GetResponseAsync().ConfigureAwait(false);}
            catch(WebException ex){ex.Response?.Dispose();throw;}
            using(response){
                int total;
                if(response.StatusCode!=HttpStatusCode.PartialContent||
                   !ValidBlock143(response.Headers["Content-Range"],response.ContentLength,offset,count,out total))
                    return null;
                string type=(response.ContentType??"").Split(';')[0].Trim().ToLowerInvariant();
                if(type!="audio/mpeg"&&type!="application/octet-stream"&&type!="audio/mp3")return null;
                byte[] data=new byte[Math.Min(total-offset,count)];
                using(var s=response.GetResponseStream()){
                    for(int at=0;at<data.Length;){
                        cancel.ThrowIfCancellationRequested();
                        int n=await s.ReadAsync(data,at,data.Length-at,cancel).ConfigureAwait(false);
                        if(n<=0)return null;
                        at+=n;
                    }
                }
                return new AudioBlock143 {bytes=data,total=total};
            }
        }
    }

    // One foreground read. A seek, song change, logout or close cancels it.
    // Return a complete block to WebView2 so its IStream never waits on I/O.
    async Task<CoreWebView2WebResourceResponse> AudioBlockResponse143(
        CoreWebView2Environment env,string id,string query){
        var m=BlockQuery143.Match(query);
        CoreWebView2WebResourceResponse Reject(int code)=>
            env.CreateWebResourceResponse(null,code,"Unavailable",Cors143);
        if(!m.Success||!CanUse10)return Reject(400);
        int offset=int.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture);
        int count=int.Parse(m.Groups[4].Value,CultureInfo.InvariantCulture);
        if(offset>=CloudMax143||count>BlockMax143)return Reject(400);
        var load=m.Groups[1].Value;
        bool standard=m.Groups[2].Success;
        int epoch=wishEpoch;
        CancelBlock143();
        using(var gate=new CancellationTokenSource()){
            block143=gate;currentLoad143=load;
            bool Current()=>CanUse10 && block143==gate && epoch==wishEpoch;
            try {
                var track=await CloudAddress143(id,load,standard);
                if(!Current())return Reject(409);
                if(track?.Item1==null)return Reject(404);
                // A legacy public link has no validated bitrate. Keep it on
                // the existing direct path and out of the MPEG block parser.
                if(track.Item2<=0)return Reject(502);
                gate.CancelAfter(offset==0?4300:7500);
                var block=await Task.Run(()=>ReadBlock143(track.Item1,offset,count,gate.Token));
                if(!Current())return Reject(409);
                if(block==null)return Reject(502);
                var headers=Cors143+"\r\nContent-Type: application/octet-stream"+
                    "\r\nAccess-Control-Expose-Headers: X-HM-Total, X-HM-Rate, X-HM-Time"
                    +"\r\nX-HM-Time: "+((track as CloudLink143)?.ms??0)+
                    "\r\nContent-Length: "+block.bytes.Length+"\r\nX-HM-Total: "+block.total+
                    "\r\nX-HM-Rate: "+track.Item2;
                return env.CreateWebResourceResponse(new MemoryStream(block.bytes,false),200,"OK",headers);
            } catch(Exception error) when(error is IOException||error is WebException||
                   error is OperationCanceledException||error is InvalidOperationException){
                if(!Current())return Reject(409);
                loaded143.Remove(id+":"+load+(standard?":s":":h"));
                return Reject(gate.IsCancellationRequested?504:503);
            } finally {
                if(block143==gate){block143=null;currentLoad143=null;}
            }
        }
    }

    // At most a few short records per failing selection. No frame polling,
    // account IDs, song titles, playback addresses or persistent media data.
    static readonly object bufferLog143=new object();
    static readonly Regex bufferMessage143=new Regex(
        @"\A(quality|direct|web|slow|recovered|failed) (start|range|decode|timeout|network|rate|wait|resume|api) [0-9]{1,3} [0-9]{1,9} [0-9]{1,9} [0-9]{1,9} [0-9]{1,3}\z");
    static void LogBuffer143(string line){
        if(line.Length>96||!bufferMessage143.IsMatch(line))return;
        string stamp=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture);
        _=Task.Run(()=>{
            try{
                lock(bufferLog143){
                    var file=new FileInfo(Path.Combine(Paths16.Base,"netease-buffer.log"));
                    string record=stamp+" "+ReleaseInfo.Current+" "+line+Environment.NewLine;
                    if(file.Exists&&file.Length>65536)File.WriteAllText(file.FullName,record);
                    else File.AppendAllText(file.FullName,record);
                }
            }catch{}
        });
    }
}
