using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

// Query only track metadata. No login state, playlist changes, audio or account identifiers.
internal static class ClientLibrary {
    public sealed class Artist { public string name; }
    public sealed class Album { public string name,picUrl,cover; }
    public sealed class Track {
        public string id,name;
        public Artist[] artists;
        public Album album;
        public long duration,playtime;
        public long nearest;
    }
    public sealed class Entry { public Track track; public long? displayOrder,randomOrder; }
    public sealed class Queue { public Entry[] list; }
    const string Lib="winsqlite3.dll";
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int n,out IntPtr stmt,IntPtr tail);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
    static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"NetEase\CloudMusic");
    static readonly JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=12*1024*1024};
    // Send only the NetEase artwork path for the matched record, without resize parameters.
    internal static string Artwork(Album album){
        if(album==null)return "";
        foreach(var raw in new[]{album.picUrl,album.cover}){
            if(string.IsNullOrEmpty(raw)||raw.Length>1200||
               !Uri.TryCreate(raw,UriKind.Absolute,out var u)||!u.IsDefaultPort||u.UserInfo!=""||
               (u.Scheme!="http"&&u.Scheme!="https")||
               !Regex.IsMatch(u.Host,@"\Ap[0-9]+\.music\.126\.net\z",RegexOptions.IgnoreCase)||
               !Regex.IsMatch(u.AbsolutePath,@"\.(jpe?g|png|webp)\z",RegexOptions.IgnoreCase))continue;
            return "https://"+u.Host+u.AbsolutePath;
        }
        return "";
    }
    static string Normal(string s)=>Regex.Replace((s??"").ToLowerInvariant(),@"[\s,，、/;&]+","");
    internal static bool Match(Track t,string title,string artist,string album){
        if(t==null||!Regex.IsMatch(t.id??"",@"\A[1-9][0-9]{0,14}\z")||t.duration<=0||t.duration>=86400000||
           Normal(title)==""||Normal(t.name)!=Normal(title))return false;
        string singers=Normal(string.Concat((t.artists??new Artist[0]).Select(x=>x?.name)));
        return (singers==Normal(artist)||Normal(t.artists?.FirstOrDefault()?.name)==Normal(artist)) && (Normal(album)==""||Normal(t.album?.name)==Normal(album));
    }
    internal static Track Find(string title,string artist,string album,bool queue){
        IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
        try{
            var file=Path.Combine(root,@"Library\webdb.dat");
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(file+"\0"),out db,1,IntPtr.Zero)==0 &&
               sqlite3_prepare16_v2(db,"SELECT jsonStr FROM historyTracks ORDER BY playtime DESC LIMIT 6",-1,out stmt,IntPtr.Zero)==0){
                long previous=0;
                Track found=null;
                while(sqlite3_step(stmt)==100){
                    var s=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0));
                    if(s==null||s.Length>65536)continue;
                    var t=js.Deserialize<Track>(s);
                    if(found!=null){
                        found.nearest=Math.Min(found.nearest,Math.Abs(found.playtime-t.playtime));
                        return found;
                    }
                    if(Match(t,title,artist,album)){
                        found=t;t.nearest=Math.Abs(previous-t.playtime);
                    }
                    previous=t.playtime;
                }
                if(found!=null)return found;
            }
        }catch{}finally{
            if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);
            if(db!=IntPtr.Zero)sqlite3_close(db);
        }
        return queue?FromQueue(title,artist,album):null;
    }
    // The observer and the prediction worker share a read-only queue snapshot.
    // Re-open only after an edit. Never publish a partially rewritten queue.
    static readonly object queueLock=new object();
    static readonly string queuePath=Path.Combine(root,@"webdata\file\playingList");
    static long queueSize;
    static DateTime queueTime;
    static Entry[] snapshot;
    static Entry[] ReadQueue(){
        lock(queueLock){
            var file=new FileInfo(queuePath);
            if(!file.Exists||file.Length>js.MaxJsonLength||(file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            long size=file.Length;var time=file.LastWriteTimeUtc;
            if(snapshot!=null&&size==queueSize&&time==queueTime)return snapshot;
            var parser=new JavaScriptSerializer{MaxJsonLength=js.MaxJsonLength};
            Queue data;
            using(var input=new FileStream(queuePath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(input)){
                if(input.Length!=size)return null;
                data=parser.Deserialize<Queue>(reader.ReadToEnd());
            }
            file.Refresh();
            if(!file.Exists||file.Length!=size||file.LastWriteTimeUtc!=time)return null;
            queueSize=size;queueTime=time;
            return snapshot=data?.list;
        }
    }
    static Track FromQueue(string title,string artist,string album){
        try{
            var entries=ReadQueue();
            if(entries==null)return null;
            Track found=null;
            foreach(var e in entries){
                if(!Match(e?.track,title,artist,album))continue;
                if(found!=null&&found.id!=e.track.id)return null;
                found=e.track;
            }
            return found;
        }catch{}
        return null;
    }

    // The playback mode is optional in SMTC. Compare only consecutive song IDs
    // with the two orders persisted by the client. Never advance its queue.
    static string[] RecentIds(){
        var ids=new System.Collections.Generic.List<string>();
        IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
        try{
            var file=Path.Combine(root,@"Library\webdb.dat");
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(file+"\0"),out db,1,IntPtr.Zero)==0 &&
               sqlite3_prepare16_v2(db,"SELECT json_extract(jsonStr,'$.id') FROM historyTracks ORDER BY playtime DESC LIMIT 5",-1,out stmt,IntPtr.Zero)==0){
                while(sqlite3_step(stmt)==100)ids.Add(Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0)));
            }
        }catch{}finally{
            if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);
            if(db!=IntPtr.Zero)sqlite3_close(db);
        }
        return ids.ToArray();
    }

    internal static Track Predict(Entry[] rows,string id,string[] recent,bool? shuffle,bool loop){
        if(rows==null||rows.Length<2||string.IsNullOrEmpty(id)||rows.Count(e=>e?.track?.id==id)!=1)return null;
        Entry[] Ordered(Func<Entry,long?> key){
            if(rows.Any(e=>e==null||!key(e).HasValue))return null;
            var sorted=rows.OrderBy(key).ToArray();
            for(int i=1;i<sorted.Length;i++)if(key(sorted[i-1])==key(sorted[i]))return null;
            return sorted;
        }
        int Consecutive(Entry[] order){
            if(order==null||recent.Length==0||recent[0]!=id)return 0;
            int cursor=Array.FindIndex(order,e=>e.track?.id==id),n=0;
            while(n+1<Math.Min(order.Length,recent.Length)){
                cursor=(cursor+order.Length-1)%order.Length;
                if(recent[n+1]==null||order[cursor].track?.id!=recent[n+1])break;
                n++;
            }
            return n;
        }
        var normal=Ordered(e=>e.displayOrder);
        var random=Ordered(e=>e.randomOrder);
        int regularHits=Consecutive(normal),randomHits=Consecutive(random);
        bool shuffled=shuffle??(randomHits>0&&randomHits>regularHits);
        var list=shuffled?random:normal;
        if(list==null)return null;
        int at=Array.FindIndex(list,e=>e.track?.id==id);
        // At a shuffle boundary the client can generate a new permutation.
        if(at==list.Length-1&&(shuffled||!loop))return null;
        var t=list[(at+1)%list.Length].track;
        if(t==null||t.id==id||string.IsNullOrWhiteSpace(t.name)||t.duration<=0||
           !Regex.IsMatch(t.id??"",@"\A[1-9][0-9]{0,14}\z"))return null;
        return t;
    }

    internal static Track Forecast(string id,bool? shuffle,bool loop){
        try{return Predict(ReadQueue(),id,shuffle.HasValue?Array.Empty<string>():RecentIds(),shuffle,loop);}
        catch{return null;}
    }

    public sealed class Item {public string lyric;}
    public sealed class Packet {public Item lrc,yrc,klyric;}
    // Client Temp filenames are opaque. Only accept an isolated write close to
    // this exact history record, never simply take the last modified lyric.
    internal static Packet Local(Track t){
        if(t==null||t.nearest<1100||t.playtime<=0)return null;
        try{
            var start=DateTimeOffset.FromUnixTimeMilliseconds(t.playtime).UtcDateTime;
            if(Math.Abs((DateTime.UtcNow-start).TotalSeconds)>t.duration*.001+900)return null;
            FileInfo candidate=null;
            foreach(var f in new DirectoryInfo(Path.Combine(root,"Temp")).EnumerateFiles()){
                if(f.Name.Length!=32||(f.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                double delta=(f.LastWriteTimeUtc-start).TotalMilliseconds;
                if(delta < -120 || delta > 570)continue;
                if(!Regex.IsMatch(f.Name,@"^[0-9a-f]{32}$"))continue;
                if(candidate!=null)return null;
                candidate=f;
            }
            if(candidate==null||candidate.Length>180000||candidate.Length<32)return null;
            var packet=js.Deserialize<Packet>(File.ReadAllText(candidate.FullName));
            if(packet?.lrc?.lyric==null&&packet?.yrc?.lyric==null&&packet?.klyric?.lyric==null)return null;
            return packet;
        }catch{return null;}
    }
}
