p=sub(p,'private bool homeHeld;','''private bool homeHeld, suppressUntilRelease;
    internal bool Desktop;
''')
p=sub(p,'int num = ((chord && left != right)', '''if(!chord||!(left||right||up||down))suppressUntilRelease=false;
        else if(Desktop)suppressUntilRelease=true;
        if(Desktop||suppressUntilRelease)chord=false;
        int num = ((chord && left != right)''')
p=sub(p,'string text = hot.Step(', 'hot.Desktop = site!=null && site.desktopKeys5;\n\t\tstring text = hot.Step(')
p=sub(p,'private async void Command(string cmd, Action dismiss)','''internal bool desktopKeys5;
    private readonly DesktopPipe desktop5=new DesktopPipe();
    private int lastDelay7=unchecked(Environment.TickCount-1000);
    private async void Command(string cmd, Action dismiss)''')
p=sub(p,'int songTicket =','''if(cmd=="watch7:on"||cmd=="watch7:off"){
            bool enable=cmd=="watch7:on"&&!shutting33;
            if(enable!=desktopKeys5){
                desktopKeys5=enable;
                Lyrics.advance24=LoadOffset24();
                if(enable)Post(js.Serialize(new {offset7=Lyrics.advance24}));
            }
            if(enable)Live.StopForClient(this);
            if(desktopKeys5)desktop5.Start(this,Post,Lyrics);
            else {desktop5.Dispose();Lyrics.DesktopText("",null);}
            ApplyMute();
            return;
        }
        if(desktopKeys5){
            if(cmd.StartsWith("live:on:")||cmd.StartsWith("coop:mode:")&&cmd!="coop:mode:0")return;
            if(cmd.StartsWith("lytime7:")){
                int delay=Lyrics.DesktopClock(cmd,Stopwatch.GetTimestamp(),DateTime.UtcNow.Ticks);
                if(delay>=0&&Environment.TickCount-lastDelay7>=750){
                    lastDelay7=Environment.TickCount;
                    Post(js.Serialize(new {delay7=delay}));
                }
                return;
            }
            if(cmd.StartsWith("lystop:")){Lyrics.Message(cmd);return;}
            if(cmd.StartsWith("lytime:"))return;
            if(cmd.StartsWith("cover7:")){hud5.SetCover(cmd.Substring(7));return;}
            if(cmd.StartsWith("artwork7:",StringComparison.Ordinal)){
                // Playback and membership state remain untouched, even before web login.
                var fields=cmd.Split(':');
                if(fields.Length!=3||!int.TryParse(fields[1],out var ticket)||
                   !Regex.IsMatch(fields[2],"^[1-9][0-9]{0,14}$"))return;
                var trackId=fields[2];
                try{
                    var details=await FeesFor24(false,trackId);
                    if(desktopKeys5&&!shutting33&&details.TryGetValue("art/"+trackId,out var picture))
                        Post(js.Serialize(new {artwork7=new {ticket,trackId,picture}}));
                }catch{}
                return;
            }
            if(cmd=="play"||cmd.StartsWith("bind:")||cmd.StartsWith("song:")||cmd.StartsWith("seek:")||
               cmd.StartsWith("vol:")||cmd.StartsWith("lystart:")||cmd.StartsWith("lywarm:"))return;
        }
        int songTicket =''')
p=sub(p,'shutting33 = true;','shutting33 = true;\n\t\tdesktop5.Dispose(); // shutdown')
p=sub(p,'if (leaving || !online || busy ||','if (desktopKeys5 || leaving || !online || busy ||')
for target in ['ui','web','player']:
    marker=target+'.CoreWebView2.IsMuted = '
    pos=p.index(marker,p.index('private void ApplyMute()'))+len(marker)
    p=p[:pos]+'desktopKeys5 || '+p[pos:]
# Entering linked playback remains an explicit choice on built-in pages.
ui=sub(ui,'function send(x){', "function send(x){\n if(x==='hide'){raw(x);return}")
coop=sub(coop,'if(n===mode)return;', 'if(n===0)resume=false;if(n===mode||n&&window.client7?.active)return;')
# Boolean live denotes a player pulse. Only object packets belong to the request queue.
coop=sub(coop,"if(!s.live){base.update(s);return}","if(!s.live||typeof s.live!=='object'){base.update(s);return}")
for marker in ("function take(m){","function settle(){","function tick(){","function go(){"):
    coop=sub(coop,marker,marker+"if(window.client7?.active)return;")
# A deliberately stopped live song is not a failed playback attempt.
coop=sub(coop,'function tick(){if(window.client7?.active)return;', 'function tick(){if(window.client7?.suspended){bad=0;return;}')
coop+='<style>\n'+read(dev/'desktop.css')+'\n</style><script>\n'+read(dev/'desktop.js').replace('SLEEVE_SVG', read(dev/'sleeve.svg'))+'\n</script>\n'

# Keep the current client's local LRC/YRC in memory for this session only.
p=sub(p,'private async void Load(string id, int seq)', '''private string localId7="";
    private List<Line> localLines7;
    internal void DesktopText(string id,Packet packet){
        var decoded=Decode(packet);
        localLines7=Usable37(decoded)?decoded:null;
        localId7=localLines7==null?"":id;
        if(localId7!=""&&localId7==song){
            lines=localLines7;
            current=-1;
            retryAt37=long.MaxValue;
        }
    }
    private async void Load(string id, int seq)''')
p=sub(p,'List<Line> list = await Cached23(id);','''List<Line> list = id==localId7 ? localLines7 : await Cached23(id);
            if(id==localId7)list=localLines7;''')

p=sub(p,'private string TimePref24 => Path.Combine(Paths16.Base, qq ?', 'private string TimePref24 => Path.Combine(Paths16.Base, desktopKeys5 ? "timingClient7.txt" : qq ?')
# Use UTC for inter-process age. Game QPC can diverge from desktop QPC. Advance only the
# observed sample. SongLyrics.Tick and World.Draw already interpolate later stages.
p=sub(p,'private string localId7="";','''internal int DesktopClock(string cmd,long now,long utc){
        var fields=cmd.Split(':');
        if(fields.Length!=6||!int.TryParse(fields[2],out var ms)||ms<0||ms>=86400000)return -1;
        bool wall=fields[5].StartsWith("u",StringComparison.Ordinal);
        long stamp=wall?utc:now;
        if(!long.TryParse(wall?fields[5].Substring(1):fields[5],out var sampled)||sampled<=0||sampled>stamp)return -1;
        double age=(stamp-sampled)*1000.0/(wall?TimeSpan.TicksPerSecond:Stopwatch.Frequency);
        if(age>1250)return -1;
        int advance=fields[3]=="1"?(int)Math.Round(age):0;
        Message("lytime:"+fields[1]+":"+(ms+advance)+":"+fields[3]+":"+fields[4]);
        return advance;
    }
    private string localId7="";''')

# Windows VK_OEM_COMMA / VK_OEM_PERIOD. Poll only, never register or swallow a system key.
p=sub(p,'private int horizontal;', '''private bool punctuationHeld;
    internal int LyricStep(bool enabled,bool comma,bool period){
        bool pressed=comma||period;
        bool fresh=pressed&&!punctuationHeld;
        punctuationHeld=pressed;
        return Desktop&&enabled&&fresh&&comma!=period?(comma?50:-50):0;
    }
    private int horizontal;''')
p=sub(p,'if (text == "home")','''int shift=hot.LyricStep(flag&&!Pressed(16)&&text==null,Pressed(188),Pressed(190));
        if(shift!=0&&site!=null&&!site.IsDisposed)site.ClientShift(shift);
        if (text == "home")''')
p=sub(p,'private void AdjustTime24(string value)','''internal void ClientShift(int ms){
        if(!desktopKeys5||shutting33||reopening||leaving)return;
        int value=Math.Max(-2000,Math.Min(2000,Lyrics.advance24+ms));
        AdjustTime24(value.ToString());
        Post(js.Serialize(new {offset7=value,hot7=true}));
    }
    private void AdjustTime24(string value)''')

# Catch a saved or pending live session even before its first UI state packet.
p=sub(p,'private static bool on;', '''internal static void StopForClient(MusicSite from){
        if(on)Message(from,"live:off");
    }
    private static bool on;''')
p=sub(p,'finding = true;', 'var session8=stop;\n        finding = true;')
p=sub(p,'finding = false;\n\t\t\tif (on)', 'finding = false;\n\t\t\tif (on && session8==stop && !target.desktopKeys5)')
