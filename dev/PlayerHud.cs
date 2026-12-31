using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

internal sealed class PlayerHud : IDisposable {
    sealed class Packet {
        public string title,artist,source,art,next;
        public bool predicted;
        public double at,len;
        public int seq,state,x,y,scale,details,fields;
        public int lyricSize=100,lyricOpacity=100;
    }
    readonly JavaScriptSerializer js=new JavaScriptSerializer();
    readonly object gate=new object();
    HudBus bus;
    int seq=-1,id,revision;
    string art="",path="";
    bool closed,loading;
    static int serial;
    static string Pref=>Path.Combine(Paths16.Base,"hud5.txt");
    // Accept 4, 7 or 8 numeric fields only. The optional visibility mask is 1..127.
    static bool Valid(string s)=>System.Text.RegularExpressions.Regex.IsMatch(s,
        @"\A[01],[0-9]{1,4},[0-9]{1,4},[0-9]{1,3}(?:,[01],[0-9]{1,3},[0-9]{1,3}(?:,(?:[1-9][0-9]?|1[01][0-9]|12[0-7]))?)?\z");
    internal static string Settings(){
        try{
            var s=File.ReadAllText(Pref);
            if(Valid(s)){
                var parts=s.Split(',');
                if(parts.Length<8&&parts[1]=="111"&&parts[2]=="219"){
                    parts[1]="97";parts[2]="646";
                    return string.Join(",",parts);
                }
                return s;
            }
        }catch{}
        return "1,97,646,100";
    }
    internal static void Save(string data){
        if(Valid(data))File.WriteAllText(Pref,data);
    }
    static void Remove(string file){try{if(file.Length>0)File.Delete(file);}catch{}}
    // Decode and downsample a bounded image on a worker. No cookies, redirects or user-provided paths.
    string desktopArt="";
    internal void SetCover(string png){desktopArt=png.Length<=62000?png:"";}
    static bool BiliImage(Uri u)=>u.Host.EndsWith(".hdslb.com",StringComparison.OrdinalIgnoreCase)||
        u.Host.EndsWith(".biliimg.com",StringComparison.OrdinalIgnoreCase);
    static Uri[] CoverUrls(string url){
        if(!Uri.TryCreate(url,UriKind.Absolute,out var u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo.Length!=0)
            return Array.Empty<Uri>();
        if(BiliImage(u)){
            // The WebView uses @160w_160h_1c.webp. GDI+ cannot read that
            // format. Ask the same CDN for a square JPEG before trying the original.
            var path=u.AbsolutePath.Split('@')[0];
            if(!path.StartsWith("/bfs/",StringComparison.Ordinal)||path.EndsWith("/"))return Array.Empty<Uri>();
            var image=new UriBuilder(u){Path=path,Query="",Fragment=""}.Uri;
            var thumb=new UriBuilder(image){Path=path+"@96w_96h_1c.jpg"}.Uri;
            return new[]{thumb,image};
        }
        if(!Array.Exists(new[]{".music.126.net",".music.163.com",".qpic.cn",".gtimg.cn"},s=>u.Host.EndsWith(s,StringComparison.OrdinalIgnoreCase)))
            return Array.Empty<Uri>();
        if(u.Host.EndsWith(".music.126.net"))u=new UriBuilder(u){Query="param=96y96"}.Uri;
        return new[]{u};
    }
    static void SaveSquare(Image image,string file){
        int w=image.Width,h=image.Height,side=Math.Min(w,h);
        using(var small=new Bitmap(96,96)){
            using(var g=Graphics.FromImage(small)){
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image,new Rectangle(0,0,96,96),(w-side)/2,(h-side)/2,side,side,GraphicsUnit.Pixel);
            }
            small.Save(file,ImageFormat.Png);
        }
    }
    static bool DownloadCover(Uri u,string file){
        var req=(HttpWebRequest)WebRequest.Create(u);
        req.AllowAutoRedirect=false;req.Timeout=3000;req.ReadWriteTimeout=3000;
        if(BiliImage(u)){
            req.Referer="https://www.bilibili.com/";
            req.UserAgent="HuntMusic/1.1";
            req.Accept="image/jpeg, image/png";
        }
        const int limit=2*1024*1024;
        using(var resp=(HttpWebResponse)req.GetResponse()){
            if(resp.StatusCode!=HttpStatusCode.OK||!resp.ContentType.StartsWith("image/")||resp.ContentLength>limit)return false;
            using(var stream=resp.GetResponseStream())
            using(var data=new MemoryStream()){
                byte[] buf=new byte[16384];int n;
                while((n=stream.Read(buf,0,buf.Length))>0){if(data.Length+n>limit)return false;data.Write(buf,0,n);}
                data.Position=0;
                using(var image=Image.FromStream(data)){
                    if(image.Width>4096||image.Height>4096)return false;
                    SaveSquare(image,file);
                    return true;
                }
            }
        }
    }
    void Load(int token,string url,string png){
        long started=Perf141.Start;
        string file="";
        try{
            lock(gate){if(closed||token!=revision)return;}
            file=Path.Combine(Path.GetTempPath(),"HMHud5-"+Guid.NewGuid().ToString("N")+".png");
            if(url.StartsWith("client7:")){
                using(var input=new MemoryStream(Convert.FromBase64String(png)))
                using(var img=Image.FromStream(input)){
                    if(img.Width!=96||img.Height!=96)return;
                    img.Save(file,ImageFormat.Png);
                }
            }else{
                bool ok=false;
                foreach(var u in CoverUrls(url)){
                    lock(gate){if(closed||token!=revision)return;}
                    try{if(DownloadCover(u,file)){ok=true;break;}}catch{Remove(file);}
                }
                if(!ok)return;
            }
            lock(gate){if(!closed&&token==revision&&url==art){path=file;file="";}}
        }catch{}finally{
            Perf141.Mark("cover_prepare",started,token);
            lock(gate){if(token==revision)loading=false;}
            Remove(file);
        }
    }
    internal void Publish(string data){
        if(closed||data.Length>5000)return;
        var p=js.Deserialize<Packet>(data);
        p.fields=HudBus.Fields(p.fields);
        if((p.fields&1)==0||p.state==0||p.art==null)p.art="";
        if(bus==null)bus=new HudBus();
        string cover;
        lock(gate){
            bool changed=seq!=p.seq;
            if(changed){seq=p.seq;id=Interlocked.Increment(ref serial);}
            // Episodes and track retries share a cover even when their sequence changes.
            if(art!=p.art||changed&&art.Length>0&&!loading&&path.Length==0){
                revision++;Remove(path);path="";art=p.art;loading=art.Length>0;
                if(loading){int token=revision;string png=desktopArt;Task.Run(()=>Load(token,p.art,png));}
            }
            cover=path;
        }
        bus.Write(new HudBus.Frame{id=id,title=p.title,artist=p.artist,source=p.source,x=p.x,y=p.y,scale=p.scale,
            details=p.details,lyricSize=p.lyricSize,lyricOpacity=p.lyricOpacity,fields=p.fields,next=p.next,predicted=p.predicted,
            at=p.at,len=p.len,state=p.state,cover=cover});
    }
    public void Dispose(){
        lock(gate){closed=true;Remove(path);path="";}
        try{bus?.Write(new HudBus.Frame());bus?.Dispose();}catch{}
    }
}
