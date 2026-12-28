using System;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.IO.MemoryMappedFiles;

// One writer and one reader per game process. The odd sequence denotes a write in progress.
internal sealed class HudBus : IDisposable {
    // Old writers leave offset 60 at zero. New writers split the source slot
    // into a short platform label and up to 200 UTF-16 units of next-track text.
    const int Source=2064,Next=2460,Cover=3064,Predicted=4064;
    const int SourceBytes=Next-Source-4,NextBytes=Cover-Next-4;
    internal static int Fields(int mask)=>mask>=1&&mask<=127?mask:127;
    internal sealed class Frame {
        public string title,artist,source,cover,next;
        public bool predicted;
        public int id,state,x,y,scale,details,lyricSize,lyricOpacity,fields;
        public long stamp;
        public double at,len;
        public double Position(long now){
            double p=at+(state==1?Math.Max(0,(now-stamp)/(double)Stopwatch.Frequency):0);
            return len>0?Math.Min(len,p):p;
        }
    }
    readonly MemoryMappedFile file;
    readonly MemoryMappedViewAccessor data;
    int last;
    Frame cached;
    // Preferences outlive the current track, even when the HUD is hidden.
    internal float LyricScale=>cached?.lyricSize>=60&&cached.lyricSize<=160?cached.lyricSize/100f:1f;
    internal float LyricOpacity=>cached?.lyricSize>=60&&cached.lyricOpacity>=0&&cached.lyricOpacity<=100?cached.lyricOpacity/100f:1f;
    internal HudBus(){
        file=MemoryMappedFile.CreateOrOpen(@"Local\HuntMusic.HUD.v1."+Process.GetCurrentProcess().Id,4096);
        data=file.CreateViewAccessor();
    }
    void Put(int offset,string value,int capacity=996){
        byte[] bytes=Encoding.UTF8.GetBytes(value??"");
        if(bytes.Length>capacity)bytes=Array.Empty<byte>();
        data.Write(offset,bytes.Length);
        if(bytes.Length>0)data.WriteArray(offset+4,bytes,0,bytes.Length);
    }
    string Get(int offset,int capacity=996){
        int n=data.ReadInt32(offset);
        if(n<=0||n>capacity)return "";
        var bytes=new byte[n];data.ReadArray(offset+4,bytes,0,n);
        return Encoding.UTF8.GetString(bytes);
    }
    internal void Write(Frame f){
        int n=data.ReadInt32(0)|1;
        data.Write(0,n);Thread.MemoryBarrier();
        data.Write(4,f.id);data.Write(8,Stopwatch.GetTimestamp());data.Write(16,f.state);
        data.Write(20,f.x);data.Write(24,f.y);data.Write(28,f.scale);
        data.Write(32,f.at);data.Write(40,f.len);
        data.Write(48,f.details);data.Write(52,f.lyricSize);data.Write(56,f.lyricOpacity);
        int fields=Fields(f.fields);
        data.Write(60,fields);
        string next=(fields&64)!=0?f.next??"":"";
        int length=Math.Min(next.Length,200);
        if(length>0&&char.IsHighSurrogate(next[length-1]))length--;
        Put(64,f.title);Put(1064,f.artist);Put(Source,f.source,SourceBytes);
        Put(Next,next.Substring(0,length),NextBytes);Put(Cover,f.cover);
        data.Write(Predicted,f.predicted&&length>0?1:0);
        Thread.MemoryBarrier();data.Write(0,unchecked(n+1));
    }
    internal Frame Read(long now){
        int n=data.ReadInt32(0);
        if((n&1)==0&&n!=last){
            Thread.MemoryBarrier();
            int mask=data.ReadInt32(60);
            var f=new Frame{id=data.ReadInt32(4),stamp=data.ReadInt64(8),state=data.ReadInt32(16),
                x=data.ReadInt32(20),y=data.ReadInt32(24),scale=data.ReadInt32(28),
                details=data.ReadInt32(48),lyricSize=data.ReadInt32(52),lyricOpacity=data.ReadInt32(56),
                at=data.ReadDouble(32),len=data.ReadDouble(40),title=Get(64),artist=Get(1064),cover=Get(Cover),
                fields=Fields(mask),source=Get(Source,mask==0?996:SourceBytes),next=(mask&64)!=0?Get(Next,NextBytes):"",
                predicted=(mask&64)!=0&&data.ReadInt32(Predicted)==1};
            Thread.MemoryBarrier();
            if(data.ReadInt32(0)==n){last=n;cached=f;}
        }
        return cached!=null&&cached.state>0&&now>=cached.stamp&&now-cached.stamp<Stopwatch.Frequency*4?cached:null;
    }
    public void Dispose(){data.Dispose();file.Dispose();}
}
