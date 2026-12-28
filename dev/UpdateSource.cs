using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Public stable releases only. The release endpoint and the starting download
// URL are constructed here. Neither a configuration file nor the UI supplies a URL.
internal sealed class UpdateSource {
    const string Repo="star-highs/HuntMusic-MHW";
    const string Releases="https://api.github.com/repos/"+Repo+"/releases/";
    const string Web="https://github.com/"+Repo+"/releases/";
    const int MaxAsset=32*1024*1024, MaxMetadata=1024*1024;
    const string Number=@"(?:0|[1-9][0-9]{0,8})";
    const string Triple=Number+@"\."+Number+@"\."+Number;
    internal readonly string Version,Sha256;
    readonly int size;

    UpdateSource(string version,string hash,int length){
        Version=version;Sha256=hash;size=length;
    }
    internal static bool Stable(string s)=>s!=null&&Regex.IsMatch(s,@"\A"+Triple+@"\z");
    internal static bool Newer(string remote,string current){
        if(!Stable(remote)||current==null||
           !Regex.IsMatch(current,@"\A"+Triple+@"(?:-rc\."+Number+@")?\z"))return false;
        var parts=current.Split('-');
        int cmp=new System.Version(remote).CompareTo(new System.Version(parts[0]));
        return cmp>0||cmp==0&&parts.Length==2;
    }
    static string Filename(string version)=>"HuntMusic-MHW-v"+version+"-Update.zip";
    static string Url(string version)=>Web+"download/v"+version+"/"+Filename(version);

    static void Require(bool ok){
        if(!ok)throw new InvalidDataException("Invalid GitHub release or update file");
    }
    static object Field(Dictionary<string,object> map,string name){
        if(map==null||!map.TryGetValue(name,out var value))throw new InvalidDataException("Missing "+name);
        return value;
    }
    static long Positive(object value){
        Require(value is int||value is long);
        long n=Convert.ToInt64(value);
        Require(n>0);
        return n;
    }
    internal static UpdateSource Latest(){
        var bytes=Read(Releases+"latest",0,null);
        Dictionary<string,object> release;
        try{
            string json=new UTF8Encoding(false,true).GetString(bytes);
            var parser=new JavaScriptSerializer{MaxJsonLength=MaxMetadata,RecursionLimit=32};
            release=parser.DeserializeObject(json) as Dictionary<string,object>;
        }catch(Exception error)when(error is ArgumentException||error is InvalidOperationException||
                                    error is FormatException||error is OverflowException){
            throw new InvalidDataException("Invalid release metadata",error);
        }
        Require(false.Equals(Field(release,"draft"))&&false.Equals(Field(release,"prerelease")));
        var tag=Field(release,"tag_name") as string;
        Require(tag!=null&&tag.StartsWith("v",StringComparison.Ordinal)&&Stable(tag.Substring(1)));
        string version=tag.Substring(1);
        Require(Field(release,"html_url") as string==Web+"tag/"+tag);
        var assets=Field(release,"assets") as object[];
        Require(assets!=null);
        UpdateSource chosen=null;
        foreach(var item in assets){
            var asset=item as Dictionary<string,object>;
            if(Field(asset,"name") as string!=Filename(version))continue;
            Require(chosen==null&&Field(asset,"state") as string=="uploaded");
            Require(Field(asset,"browser_download_url") as string==Url(version));
            long length=Positive(Field(asset,"size"));
            Require(length>=32&&length<=MaxAsset);
            var digest=Field(asset,"digest") as string;
            Require(digest!=null&&Regex.IsMatch(digest,@"\Asha256:[0-9a-fA-F]{64}\z"));
            chosen=new UpdateSource(version,digest.Substring(7).ToLowerInvariant(),(int)length);
        }
        Require(chosen!=null);
        return chosen;
    }

    internal byte[] Download(Action<int> percent){
        var bytes=Read(Url(Version),size,percent);
        using(var hash=SHA256.Create()){
            var actual=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            if(actual!=Sha256)throw new CryptographicException("Update SHA-256 mismatch");
        }
        Require(bytes[0]=='P'&&bytes[1]=='K'&&bytes[2]==3&&bytes[3]==4);
        percent?.Invoke(100);
        return bytes;
    }

    internal sealed class Reply:IDisposable {
        internal int Status;
        internal bool Exhausted;
        internal long Length;
        internal string Location;
        internal Stream Body;
        internal IDisposable Owner {get;set;}
        public void Dispose(){try{Body?.Dispose();}finally{Owner?.Dispose();}}
    }
#if SOURCE_TEST
    // Only the test executable has an HTTP fixture. Never fall through to the network.
    internal static Func<HttpWebRequest,Reply> Fixture;
#endif
    static Reply Open(string url,bool metadata,int timeout){
        // Runs only in the isolated .NET Framework helper. Older framework
        // defaults may otherwise negotiate TLS 1.0 with the API.
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.Method="GET";
        req.Accept=metadata?"application/vnd.github+json":"application/octet-stream";
        req.UserAgent="HuntMusic-MHW-Updater";
        req.AllowAutoRedirect=false;
        req.UseDefaultCredentials=false;
        req.CachePolicy=new RequestCachePolicy(RequestCacheLevel.BypassCache);
        req.Timeout=Math.Min(15000,timeout);
        req.ReadWriteTimeout=Math.Min(12000,timeout);
#if SOURCE_TEST
        return Fixture(req);
#else
        HttpWebResponse response;
        try{response=(HttpWebResponse)req.GetResponse();}
        catch(WebException e)when(e.Response is HttpWebResponse){response=(HttpWebResponse)e.Response;}
        try{
            return new Reply{Owner=response, Status=(int)response.StatusCode, Length=response.ContentLength,
                Exhausted=response.Headers["X-RateLimit-Remaining"]=="0"||response.Headers["Retry-After"]!=null,
                Location=response.Headers[HttpResponseHeader.Location],
                Body=response.StatusCode==HttpStatusCode.OK?response.GetResponseStream():null};
        }catch{response.Dispose();throw;}
#endif
    }

    static bool AssetRedirect(string location){
        // No API redirects, userinfo, alternate ports, suffix matches, fragments or arbitrary paths.
        return location!=null&&location.Length<=8192&&Regex.IsMatch(location,
            @"\Ahttps://(?:release-assets|objects)\.githubusercontent\.com/github-production-release-asset(?:-[a-z0-9]+)?/[0-9]+/[A-Za-z0-9_-]+(?:\?[^#\\\s]+)?\z");
    }
    internal sealed class RateLimited:WebException{}
    static byte[] Read(string url,int expected,Action<int> progress){
        bool metadata=expected==0;
        int cap=metadata?MaxMetadata:expected;
        int timeout=metadata?20000:120000;
        var watch=Stopwatch.StartNew();
        int Remaining(){
            long ms=timeout-watch.ElapsedMilliseconds;
            if(ms<=0)throw new WebException("GitHub timeout",WebExceptionStatus.Timeout);
            return (int)ms;
        }
        for(int hops=0;;hops++){
            using(var reply=Open(url,metadata,Remaining())){
                switch(reply.Status){
                    case 429:case 403 when reply.Exhausted:throw new RateLimited();
                    case 404:throw new FileNotFoundException("Stable release unavailable");
                    case 301:case 302:case 303:case 307:case 308:
                        Require(!metadata&&hops<3&&AssetRedirect(reply.Location));
                        url=reply.Location;
                        continue;
                    case 200:break;
                    default:throw new WebException("GitHub HTTP "+reply.Status,WebExceptionStatus.ProtocolError);
                }
                Require(reply.Body!=null&&reply.Length<=cap&&(reply.Length==-1||reply.Length>0));
                Require(metadata||reply.Length==-1||reply.Length==expected);
                byte[] bytes=new byte[cap];
                int used=0,last=-1;
                while(used<cap){
                    Remaining();
                    int count=reply.Body.Read(bytes,used,Math.Min(65536,cap-used));
                    if(count==0)break;
                    used+=count;
                    if(progress!=null){
                        int value=(int)(99L*used/cap);
                        if(value!=last){last=value;progress(value);}
                    }
                }
                Require(used>0&&(used<cap||reply.Body.ReadByte()==-1));
                Require((reply.Length<0||reply.Length==used)&&(metadata||used==expected));
                if(used!=bytes.Length)Array.Resize(ref bytes,used);
                return bytes;
            }
        }
    }
}
