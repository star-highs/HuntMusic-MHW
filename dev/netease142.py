"""Cloud playback recovery. Apply after the source, stall and lyric patches."""

# The account request already asks for 320 kbps. A lower, complete MP3 may
# be returned for the same user and song. Keep all original validation and
# the public meaning of ValidateSource37 (320 only).
p=sub(p,'private sealed class Source37\n\t{','''private sealed class Source37
    {
        public string type { get; set; }
        public string encodeType { get; set; }''')
p=sub(p,'internal static Uri ValidateSource37(string id, string json)\n\t{','''internal static Uri ValidateSource37(string id, string json)
    {
        var url=ValidateSource142(id,json,out int kbps);
        return kbps==320?url:null;
    }

    static Uri ValidateSource142(string id,string json,out int kbps)
    {
        kbps=0;''')
p=sub(p,'source.br != 320000 || source.time <= 0','''source.time <= 0 ||
            (source.br!=320000&&source.br!=256000&&source.br!=192000&&source.br!=128000)''')
p=sub(p,'return new UriBuilder(result)\n\t\t{\n\t\t\tScheme = "https",','''if(source.br!=320000){
            if(!string.IsNullOrEmpty(source.type)&&!String.Equals(source.type,"mp3",StringComparison.OrdinalIgnoreCase))return null;
            if(!string.IsNullOrEmpty(source.encodeType)&&!String.Equals(source.encodeType,"mp3",StringComparison.OrdinalIgnoreCase))return null;
            if(string.IsNullOrEmpty(source.type)&&string.IsNullOrEmpty(source.encodeType)&&
               !result.AbsolutePath.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase))return null;
        }
        kbps=source.br/1000;
        return new UriBuilder(result)
        {
            Scheme = "https",''')
p=sub(p,'private async Task<Uri> TryHigh37(string id)','private async Task<Tuple<Uri,int>> TryHigh37(string id)')
p=sub(p,'WebView2 tab = await SourceView(false);','''int epoch=wishEpoch;
        WebView2 tab = await SourceView(false);''')
p=sub(p,'if(tab==null||tab.IsDisposed)return null;','if(tab==null||tab.IsDisposed||epoch!=wishEpoch)return null;')
# The browser aborts this request after 3.5 s. Previously the host discarded
# the result at 1.8 s, even if it arrived within the browser's deadline.
# Let the last poll collect a response that arrived just before the timeout.
# Keep a separate cleanup for a host that switched tabs or was closed.
p=sub(p,'const timer=setTimeout(()=>{abort.abort();delete window[k]},3500);',
       "setTimeout(()=>{if(window[k]==='pending'){window[k]=null;abort.abort()}},3500);setTimeout(()=>{delete window[k]},5000);")
p=sub(p,'if(k in window)window[k]=r?.data?.[0]||null;',
       "if(window[k]==='pending')window[k]=r?.data?.[0]||null;")
p=sub(p,'while (watch.ElapsedMilliseconds < 1800 && !tab.IsDisposed',
        'while (watch.ElapsedMilliseconds < 3600 && epoch==wishEpoch && !tab.IsDisposed')
p=sub(p,'return ValidateSource37(id, text);','''if(!CanUse10||epoch!=wishEpoch||tab.IsDisposed||tab!=Service10("ne").web)return null;
                    var uri=ValidateSource142(id,text,out int kbps);
                    return uri==null?null:Tuple.Create(uri,kbps);''')

# The UI distinguishes each Audio element from obsolete preloads, even for
# the same song. Echo voices keep using the original untagged message format.
p=rewrite_between(p,'\t\t\t\tUri uri2 = ((uri.Query == "?standard")',
                  '\t\t\t\t\te.Response = env.CreateWebResourceResponse(null, 302, "Found"',r'''                string load142=Regex.IsMatch(uri.Query,@"^\?hm142=[1-9][0-9]{0,15}$")?uri.Query.Substring(7):null;
                int session142=wishEpoch;
                var resolved=uri.Query=="?standard"?null:await TryHigh37(id);
                if(!CanUse10||session142!=wishEpoch)return;
                if(resolved!=null&&(load142!=null||resolved.Item2==320))
                {
                    var uri3=resolved.Item1;
                    if(load142!=null)Post(js.Serialize(new {route142=id,load142,kbps142=resolved.Item2}));
                    else Post(js.Serialize(new {high37=id}));
''')
p=sub(p,'HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://music.163.com/song/media/outer/url?id="',
      '''if(load142!=null)Post(js.Serialize(new {route142=id,load142,kbps142=0}));
                HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://music.163.com/song/media/outer/url?id="''')
p=sub(p,'if (!Uri.TryCreate(webResponse.Headers["Location"], UriKind.Absolute, out var result)',
      '''if(!CanUse10||session142!=wishEpoch)return;
                    if (!Uri.TryCreate(webResponse.Headers["Location"], UriKind.Absolute, out var result)''')
p=sub(p,'Post(js.Serialize(new\n\t\t\t\t\t{\n\t\t\t\t\t\tstandard37 = id','''if(load142==null&&uri.Query!="?standard")Post(js.Serialize(new
                    {
                        standard37 = id''')

ui=sub(ui,'const warm=new Map();',"const warm=new Map();\n"+read(dev/'netease142.js'))
ui=sub(ui,"a.src='https://audio.huntmusic.invalid/'+t[0];","a.src=sourceUrl142(a,t[0]);",2)
ui=sub(ui,' if(!idOK(t)||warm.has(t[0])||engine.dataset.id===t[0])return;',
       ' if(!idOK(t)||warm.has(t[0])||engine.dataset.id===t[0]||deferPrime142())return;')
ui=rewrite_between(ui,' if(s.high37){',' if(s.mediaKey){',''' if(s.route142){route142(s);return}
 if(s.high37||s.standard37)return;
''')
ui=sub(ui,' if(w.at===null||Math.abs(at-w.at)>.04){',""" if(w.source==='ne'&&stalled){w.tail=null;return}
 if(w.at===null||Math.abs(at-w.at)>.04){""")
ui=sub(ui," if(now-w.last<(!w.started&&w.source==='qq'?32000:16000))return;",
       " if(recover142(w,now))return;\n if(now-w.last<(!w.started&&w.source==='qq'?32000:16000))return;")
ui=sub(ui,' if(prior===t[0]&&previous.readyState>=1&&!previous.error){picked=previous}',
       """ const reusable142=src!=='ne'||previous.readyState>=3&&!previous.seeking;
 if(prior===t[0]&&previous.readyState>=1&&!previous.error&&reusable142){picked=previous}""")
ui=sub(ui,'else if(prior&&previous.readyState>=2&&!previous.error)',
       'else if(prior&&prior!==t[0]&&previous.readyState>=2&&!previous.error&&(!/^\\d+$/.test(prior)||previous.readyState>=3&&!previous.seeking))')
ui=sub(ui,'const knownFailed=!!picked?.error;if(knownFailed){dispose(picked);picked=null}',
       """const knownFailed=!!picked?.error&&src!=='ne';
 if(picked?.error){dispose(picked);picked=null}""")
ui=sub(ui,' function fallback(){\n  if(token!==stream||!local||!watch13||watch13.hold)return;',
       """ let attempt142=0;
 function play142(){
  const attempt=++attempt142;
  const fail=()=>{if(attempt===attempt142)fallback()};
  a.onerror=fail;
  a.play().catch(e=>{if(e.name!=='AbortError'&&!a.error)fail()})
 }
 function fallback(){
  if(token!==stream||a!==engine||!local||!watch13||watch13.hold||window.client7?.suspended)return;
  rememberPosition142(a,watch13);""")
ui=sub(ui,'   if(a.currentTime>2&&a.duration>0)seekLater=a.currentTime/a.duration*1000;',
       """   delete a.dataset.load142;delete a.dataset.kbps142;delete a.dataset.high;
   notice('网易云 · 正在切换标准链接…');""")
ui=sub(ui,"a.play().catch(e=>{if(e.name!=='AbortError'&&!a.error)fallback()})","play142()",2)
ui=sub(ui,'a.ontimeupdate=a.onpause=()=>{sync11();paint()};a.onerror=fallback;',
       'a.ontimeupdate=a.onpause=()=>{sync11();paint()};')
ui=sub(ui,'a.onloadedmetadata=()=>{if(seekLater!==null){jump(seekLater,true);seekLater=null}};',
       """const resume142=()=>{
  if(local&&a===engine&&token===stream&&watch13?.source==='ne')
   restore142(watch13,a.duration,a.currentTime,t=>{a.currentTime=t})
 };
 a.onloadedmetadata=()=>{
  if(!local||a!==engine||token!==stream)return;
  if(seekLater!==null){jump(seekLater,true);seekLater=null}else resume142()
 };""")
ui=sub(ui,"sync11();adjust(a);notice(a.dataset.high&&!a.dataset.standard?'正在播放 · 320 kbps':'正在播放');paint()",
       """resume142();sync11();adjust(a);resumePrime142();
   notice(a.dataset.kbps142&&!a.dataset.standard?'正在播放 · '+a.dataset.kbps142+' kbps':'正在播放');paint()""")
ui=sub(ui,"clock11(token,a.currentTime,false);notice('正在缓冲…')",
       "clock11(token,a.currentTime,false);notice(src==='ne'?buffering142(a):'正在缓冲…')")
ui=sub(ui," resetClock13();lastSeek=Date.now();", """ if(watch13)watch13.resume142=0;
 resetClock13();lastSeek=Date.now();""")
ui=sub(ui,'    if(engine.ended)finish13(token);',"""    if(engine.ended)finish13(token);
    else if(engine.error&&watch13?.source==='ne'&&watch13.fallback)watch13.fallback();""")
ui=sub(ui,' if(s.finished){finish13(s.seq);return}',""" if(watch13.source==='ne'&&!webSeen&&s.mediaId&&s.mediaId!==queue[index]?.[0])return;
 if(s.finished){finish13(s.seq);return}""")
ui=sub(ui,' if(s.live&&(QQ||!s.mediaId||s.mediaId===queue[index]?.[0]))progress13',
       """ if(watch13.source==='ne'&&s.live&&s.playing&&!s.stalled&&(!s.mediaId||s.mediaId===queue[index]?.[0])){
  resumePrime142();
  if(restore142(watch13,s.len,s.at,t=>raw('seek:'+Math.round(1000*t/s.len))))return
 }
 if(s.live&&(QQ||!s.mediaId||s.mediaId===queue[index]?.[0]))progress13""")
