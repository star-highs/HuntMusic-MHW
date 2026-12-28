using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

// This process has no transport interface. Closing stdin ends the observer.
internal static class Desktop {
    static readonly JavaScriptSerializer js=new JavaScriptSerializer();
    static readonly Stopwatch clock=Stopwatch.StartNew();
    static long Now=>clock.ElapsedMilliseconds;
    static GlobalSystemMediaTransportControlsSessionManager manager;
    static Session Find(){
        Session match=null;
        foreach(var s in manager.GetSessions()){
            if(!string.Equals(s.SourceAppUserModelId,"cloudmusic.exe",StringComparison.OrdinalIgnoreCase))continue;
            if(match!=null)return null;
            match=s;
        }
        return match;
    }
    sealed class Art {public string hud,preview;}
    // Keep the small HUD packet separate. When no online art is available the
    // panel can still use the larger image supplied by the desktop session.
    static Art DecodeArt(byte[] data){
        using(var mem=new MemoryStream(data))
        using(var img=Image.FromStream(mem)){
            int edge=Math.Max(img.Width,img.Height);
            if(edge>4096)return null;
            var art=new Art();
            using(var scaled=new Bitmap(img,96,96))
            using(var png=new MemoryStream()){
                scaled.Save(png,ImageFormat.Png);
                art.hud=Convert.ToBase64String(png.ToArray());
            }
            if(edge<=96)return art;
            if(edge<=1280&&data.Length<=240000&&img.RawFormat.Guid==ImageFormat.Jpeg.Guid){
                art.preview=Convert.ToBase64String(data);
                return art;
            }
            double k=Math.Min(1,800d/edge);
            using(var preview=new Bitmap(img,Math.Max(1,(int)(img.Width*k)),Math.Max(1,(int)(img.Height*k))))
            using(var jpg=new MemoryStream()){
                preview.Save(jpg,ImageFormat.Jpeg);
                if(jpg.Length<=240000)art.preview=Convert.ToBase64String(jpg.ToArray());
            }
            return art;
        }
    }
    static Art Thumbnail(IRandomAccessStreamReference src){
        if(src==null)return null;
        try{
            var job=src.OpenReadAsync();
            for(int i=0;i<70&&(int)job.Status==0;i++)Thread.Sleep(10);
            using(var input=job.GetResults()){
                if(input.Size<32||input.Size>4194304)return null;
                using(var reader=new DataReader(input)){
                    var load=reader.LoadAsync((uint)input.Size);
                    for(int i=0;i<70&&(int)load.Status==0;i++)Thread.Sleep(10);
                    byte[] data=new byte[load.GetResults()];
                    reader.ReadBytes(data);
                    return DecodeArt(data);
                }
            }
        }catch{return null;}
    }
    static string key="";
    static long start,stamp,lookup,sample,barAt,lastSend,coverAt;
    static bool running,hasTime;
    static double pos,len;
    static int serial,tries,artTries;
    static ClientLibrary.Track track;
    static Task<Art> image;
    static string picture="";
    static Task<double> bar;
    static int barTrack;
    static double lastRatio=-1;
    static long sameSince;
    static string priorArt,previousArt;
    static bool gotLyrics;
    static Task<ClientLibrary.Track> pendingNext;
    static ClientLibrary.Track next;
    static long checkNext;
    static int nextSerial,jobSerial;
    static bool? lastShuffle;
    static bool lastLoop,lastRepeat;
    static void UpdateNext(GlobalSystemMediaTransportControlsSessionPlaybackInfo info,long now){
        bool? shuffle=null;
        bool loop=false,repeat=false;
        // Many desktop sessions omit these optional playback properties.
        try{
            if(info.IsShuffleActive==true||info.Controls.IsShuffleEnabled)shuffle=info.IsShuffleActive;
            var mode=info.AutoRepeatMode;
            loop=mode==Windows.Media.MediaPlaybackAutoRepeatMode.List;
            repeat=mode==Windows.Media.MediaPlaybackAutoRepeatMode.Track;
        }catch{}
        if(nextSerial!=serial||shuffle!=lastShuffle||loop!=lastLoop||repeat!=lastRepeat){
            nextSerial=serial;lastShuffle=shuffle;lastLoop=loop;lastRepeat=repeat;
            checkNext=0;next=null;jobSerial=-1;
        }
        if(pendingNext!=null&&pendingNext.IsCompleted){
            if(jobSerial==serial)next=pendingNext.Status==TaskStatus.RanToCompletion?pendingNext.Result:null;
            pendingNext=null;
        }
        if(repeat||track==null||pendingNext!=null||now<checkNext)return;
        // Only a matched current song can start a prediction. Keep queue I/O
        // and JSON parsing off the SMTC polling/lyrics clock.
        string id=track.id;
        jobSerial=serial;
        checkNext=now+2000;
        pendingNext=Task.Run(()=>ClientLibrary.Forecast(id,shuffle,loop));
    }
    static void Send(object msg){Console.WriteLine(js.Serialize(new{desktop7=msg}));lastSend=Now;}
    static void Lost(){
        if(key!=""||Now-lastSend>=800||serial==0){
            key="";track=null;image=null;priorArt=null;next=null;
            Send(new{state="missing",serial=++serial});
        }
    }
    static string Short(string value)=>string.IsNullOrWhiteSpace(value)?"":value.Trim().Substring(0,Math.Min(160,value.Trim().Length));
    static void Poll(){
        if(manager==null){
            var op=GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            for(int i=0;i<80&&(int)op.Status==0;i++)Thread.Sleep(15);
            manager=op.GetResults();
        }
        var s=Find();
        if(s==null){Lost();return;}
        var job=s.TryGetMediaPropertiesAsync();
        for(int i=0;i<80&&(int)job.Status==0;i++)Thread.Sleep(5);
        var m=job.GetResults();
        var info=s.GetPlaybackInfo();
        var timeline=s.GetTimelineProperties();
        bool play=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        string title=Short(m.Title),artist=Short(m.Artist),album=Short(m.AlbumTitle);
        if(title==""||info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed){Lost();return;}
        string identity=title+"\n"+artist+"\n"+album;
        long sampledAt=DateTime.UtcNow.Ticks;
        long now=Now;
        bool changed=identity!=key;
        if(changed){
            key=identity;serial++;start=stamp=now;sample=lookup=coverAt=now;
            tries=artTries=0;previousArt=priorArt;priorArt="";gotLyrics=false;image=null;barAt=-10000;
            running=false;track=null;picture="";pos=len=0;hasTime=false;lastRatio=-1;
        }
        if(running)pos+=(now-stamp)*.001;
        stamp=now;
        if(play!=running){sample=now;lastRatio=-1;}
        running=play;
        if(now>=lookup){
            var found=ClientLibrary.Find(title,artist,album,tries==3);
            if(found!=null){
                if(track!=null&&(found.id!=track.id||found.playtime>track.playtime+1500&&track.playtime>0)){
                    serial++;sample=now;pos=0;barAt=-10000;hasTime=false;start=now;gotLyrics=false;
                    previousArt=priorArt;priorArt="";artTries=0;coverAt=now;image=null;lastRatio=-1;tries=0;
                }
                track=found;len=track.duration*.001;
                picture=ClientLibrary.Artwork(track.album);
                double age=(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-track.playtime)*.001;
                if(!hasTime&&age>=0&&age<len&&now-start<1400&&(serial==1||age<3||previousArt==null))pos=age;
                if(!gotLyrics&&tries<7){
                    var cached=ClientLibrary.Local(track);
                    if(cached!=null){
                        Console.WriteLine(js.Serialize(new{local7=track.id,packet=cached}));
                        gotLyrics=true;
                    }
                }
                hasTime=true;
            }
            tries++;
            lookup=now+(tries<6&&!gotLyrics?120:track==null?2500:9000);
        }
        string art=null,preview=null;
        if(image!=null&&image.IsCompleted){
            var decoded=image.Result;image=null;
            if(decoded!=null&&decoded.hud!=priorArt&&(decoded.hud!=previousArt||now-start>=700)){
                art=priorArt=decoded.hud;preview=decoded.preview;
            }
        }
        if(image==null&&now>=coverAt&&m.Thumbnail!=null){
            var thumbnail=m.Thumbnail;
            image=Task.Run(()=>Thumbnail(thumbnail));artTries++;
            coverAt=now+(artTries<4?160:artTries==4?570:priorArt==""?2500:12000);
        }
        bool native=timeline.EndTime.TotalSeconds>0&&timeline.Position.TotalSeconds>=0;
        if(native){
            len=timeline.EndTime.TotalSeconds;pos=timeline.Position.TotalSeconds;
            if(play)pos+=Math.Max(0,(DateTimeOffset.UtcNow-timeline.LastUpdatedTime).TotalSeconds)*(info.PlaybackRate??1);
            hasTime=true;
        }else if(len>0){
            if(bar!=null&&bar.IsCompleted){
                double ratio=bar.Result;bar=null;
                if(barTrack==serial&&ratio>=0&&now-sampled<800){
                    double measured=ratio*len+(play?(now-sampled)*.001:0);
                    if(ratio!=lastRatio){sameSince=now;lastRatio=ratio;}
                    // An occluded/frozen client must not drag the clock back repeatedly.
                    if((!play||now-sameSince<1350)&&(now-start>1150||Math.Abs(measured-pos)<.65)){
                        // The standard theme moves in one-second steps. Keep the interpolated
                        // clock monotonic between genuine jumps and center that interval.
                        if(!play||Math.Abs(measured-pos)>1.45)pos=measured;
                        else if(measured>pos+.12||pos>measured+1.05)pos+=(measured+.4-pos)*.45;
                        barAt=now;hasTime=true;
                    }
                }
            }
            if(bar==null&&now>=sample){
                sample=now+(play?470:800);barTrack=serial;sampled=now;
                bar=Task.Run(()=>{try{return ClientBar.Sample();}catch{return -1.0;}});
            }
        }
        if(len>0)pos=Math.Min(pos,len);
        UpdateNext(info,now);
        string nextTitle=Short(next?.name);
        string nextArtist=next?.artists==null?"":Short(string.Join(" / ",next.artists.Select(a=>a?.name)));
        if(track?.artists?.Length>1)artist=Short(string.Join(" / ",track.artists.Select(a=>a?.name)));
        if(album=="")album=Short(track?.album?.name);
        Send(new{serial,sample="u"+sampledAt.ToString(System.Globalization.CultureInfo.InvariantCulture),title,artist,album,playing=play,at=pos,len,id=track?.id??"",art,preview,picture,nextTitle,nextArtist,
            timing=native?"smtc":now-barAt<1600?"bar":"estimated",state="track"});
    }
    static long sampled;
    static void Main(){
        Console.InputEncoding=Console.OutputEncoding=new UTF8Encoding(false);
        ClientBar.SetProcessDPIAware();
        new Thread(()=>{try{while(Console.ReadLine()!=null){}}finally{Environment.Exit(0);}}){IsBackground=true}.Start();
        while(true){
            try{Poll();}catch{manager=null;Lost();}
            Thread.Sleep(key==""?450:100);
        }
    }
}
