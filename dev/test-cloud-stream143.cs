// Real WebView2, account bridge and native transport. Only the test program
// maps the synthetic media host to a private loopback listener. The endpoint
// returns MP3 silence with an ID3 padding tag, no library or external CDN.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

partial class SwitchWebView {
    sealed class Fixture143:IWebRequestCreate,IDisposable {
        readonly TcpListener server=new TcpListener(IPAddress.Loopback,0);
        readonly string key="/"+Guid.NewGuid().ToString("N");
        readonly string endpoint;
        internal int reads,skipped;
        internal Fixture143(){
            server.Start();
            endpoint="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+key;
            if(!WebRequest.RegisterPrefix("https://hm-test-143.music.126.net/",this))
                throw new Exception("Loopback registration failed");
            _=Accept();
        }
        public WebRequest Create(Uri uri){
            if(uri.Host!="hm-test-143.music.126.net"||!Regex.IsMatch(uri.AbsolutePath,@"^/300000000[3-6]-(standard|exhigh)\.mp3$"))
                throw new InvalidOperationException("Unexpected fixture");
            var request=WebRequest.Create(endpoint+uri.AbsolutePath);
            request.Proxy=null;return request;
        }
        public void Dispose(){server.Stop();}
        async Task Accept(){
            try{
                while(true){var c=await server.AcceptTcpClientAsync().ConfigureAwait(false);_=Serve(c);}
            }catch(Exception e)when(e is SocketException||e is ObjectDisposedException||e is InvalidOperationException){}
        }
        static byte[] Part(int at,int length,bool high){
            // MPEG 1 Layer III / 48 kHz. Zero-length granules decode to silence.
            int frame=high?960:384;
            byte[] chunk=new byte[length];
            for(int j=0;j<chunk.Length;j++){
                int pos=at+j-Prefix;
                if(pos<0)continue;
                int k=pos%frame;
                chunk[j]=(byte)(k==0?255:k==1?251:k==2?(high?228:148):0);
            }
            if(at==0)Array.Copy(new byte[]{73,68,51,4,0,0,0,8,0,0},chunk,10);
            return chunk;
        }
        const int Prefix=131072+10;
        async Task Serve(TcpClient client){
            try{
                using(client)
                using(var sock=client.GetStream())
                using(var reader=new StreamReader(sock,Encoding.ASCII)){
                    string url=await reader.ReadLineAsync().ConfigureAwait(false);
                    if(url==null||!url.StartsWith("GET "+key+"/",StringComparison.Ordinal))return;
                    string range="";
                    for(int i=0;i<50;i++){
                        var line=await reader.ReadLineAsync().ConfigureAwait(false);
                        if(string.IsNullOrEmpty(line))break;
                        if(line.StartsWith("Range: ",StringComparison.OrdinalIgnoreCase))range=line.Substring(7);
                    }
                    var m=Regex.Match(range,@"^bytes=(\d+)-(\d+)$");
                    if(!m.Success)return;
                    bool high=url.Contains("exhigh");
                    bool bare=url.Contains("3000000006-");
                    int total=(bare?0:Prefix)+3750*(high?960:384);
                    int start=int.Parse(m.Groups[1].Value),end=Math.Min(total-1,int.Parse(m.Groups[2].Value));
                    if(start>end||end-start>=262144)return;
                    System.Threading.Interlocked.Increment(ref reads);
                    if(start==Prefix)System.Threading.Interlocked.Increment(ref skipped);
                    if(url.Contains("3000000004-")&&high)await Task.Delay(690).ConfigureAwait(false);
                    if(url.Contains("3000000005-"))await Task.Delay(1300).ConfigureAwait(false);
                    int size=end-start+1;
                    var header=Encoding.ASCII.GetBytes("HTTP/1.1 206 Partial Content\r\nConnection: close\r\n"+
                        "Content-Type: audio/mpeg\r\nContent-Range: bytes "+start+"-"+end+"/"+total+
                        "\r\nContent-Length: "+size+"\r\n\r\n");
                    await sock.WriteAsync(header,0,header.Length).ConfigureAwait(false);
                    await sock.WriteAsync(Part(start+(bare?Prefix:0),size,high),0,size).ConfigureAwait(false);
                }
            }catch(Exception e)when(e is SocketException||e is IOException||e is ObjectDisposedException){}
        }
    }

    static async Task CheckStreaming143(){
        using(var media=new Fixture143()){
            int direct=redirect143;
            await Js("window.MediaSource=window.testMediaSource;stopLocal();level=0;select143(3000000003)");
            await WaitFor("!!engine.pipe143&&engine.muted&&engine.currentTime>.35&&engine.webkitAudioDecodedByteCount>0");
            if(!ui.CoreWebView2.IsMuted||media.skipped!=1||media.reads<2)
                throw new Exception("Silent route or ID3 skip failed");
            await Js("jump(780,true)");
            await WaitFor("local&&!engine.seeking&&engine.currentTime>70.5&&engine.currentTime<75");
            await Js("audioCommand('play')");
            await WaitFor("engine.paused&&watch13.hold");
            await Js("jump(120,true);audioCommand('play')");
            await WaitFor("local&&!engine.seeking&&engine.currentTime>11&&engine.currentTime<15");
            Console.WriteLine("PASS MP3 media source, verified ranges, ID3, forward/backward seek, pause and resume");
            await Js("select143(3000000005)");
            await WaitFor("!!engine.pipe143");
            await Task.Delay(300);
            await Js("select143(3000000004)");
            await WaitFor("engine.dataset.id==='3000000004'&&engine.dataset.kbps142==='128'&&engine.currentTime>.5");
            if(redirect143!=direct||await Js("window.errors10.length")!="0")
                throw new Exception("Unexpected direct playback");
            Console.WriteLine("PASS late transfer canceled, slow 320 stream switches to authorized 128");
            if(await Js("preferStandardUntil143-performance.now()>110000&&preferStandardUntil143-performance.now()<=120000")!="true")
                throw new Exception("Slow transfer backoff deadline");
            await Js("select143(3000000006)");
            await WaitFor("engine.dataset.id==='3000000006'&&engine.dataset.kbps142==='128'&&engine.currentTime>.3");
            // Move only the temporary deadline, leaving the playback clock real.
            await Js("preferStandardUntil143=performance.now()-1;select143(3000000006)");
            await WaitFor("!!engine.pipe143&&!engine.dataset.standard&&engine.dataset.kbps142==='320'&&engine.currentTime>.35");
            if(redirect143!=direct||!ui.CoreWebView2.IsMuted||await Js("window.errors10.length")!="0")
                throw new Exception("MP3 without ID3 or high quality recovery failed");
            await Js("stopLocal()");
            Console.WriteLine("PASS bare MP3, temporary slow-link preference, expiry restores 320 on selection");
        }
    }
}
