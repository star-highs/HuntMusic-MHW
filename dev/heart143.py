"""Keep the official cloud bridge identical in the build and verification."""


def cloud_patch143(resource, dev):
    src = resource.decode('utf8')
    start, end = 'const cloud38=', 'function pulse(){'
    more = 'more:!!(window.__hmLists?.busy.size||window.__hmLists?.out.length)'
    for marker in (start, end, more, "if(!p)return {note:'正在连接网易云…'};"):
        if src.count(marker) != 1:
            raise ValueError('Unexpected cloud heart bridge: ' + marker)
    cloud = (dev / 'heart143-cloud.js').read_text(encoding='utf-8-sig').rstrip()
    src = src[:src.index(start)] + cloud + '\n\n' + src[src.index(end):]
    # Page requests normally keep the hidden WebView alive for only 3.2 s.
    # Continue its existing pump while an accepted heart command is pending.
    src = src.replace(more, 'more:!!(cloud38.busy||window.__hmLists?.busy.size||window.__hmLists?.out.length)')
    src = src.replace("if(!p)return {note:'正在连接网易云…'};",
                      "if(!p)return {note:'正在连接网易云…',more:cloud38.busy,hearts38:take38()};")
    return src.encode('utf8')


def patch_player143(p, ui, coop, dev, sub, rewrite_between):
    # Reject unavailable sessions explicitly before Dispatch10's generic
    # login gate. Deliver failure only to the request that initiated it.
    p = rewrite_between(p, '\t\t\tif (!qq && (cmd.StartsWith("likes38:")',
                        '\t\t\tswitch (cmd)', '')
    marker = 'if (cmd.StartsWith("ly",StringComparison.Ordinal)){Lyrics.Message(cmd);return;}'
    p = sub(p, marker, r'''if(cmd.StartsWith("likes38:",StringComparison.Ordinal)||cmd.StartsWith("like38:",StringComparison.Ordinal)){
                if(!Regex.IsMatch(cmd,@"\A(likes38:[0-9]{1,16}|like38:[0-9]{1,16}:[0-9]{1,15}:(add|del))\z"))return;
                var f143=cmd.Split(':');
                string why143="login";
                try{
                    if(!qq&&!bili&&CanUse10&&Viewing10&&AccountReady10&&
                       web?.Source?.Host=="music.163.com"&&web.Source.Scheme=="https"&&web.Source.IsDefaultPort){
                        why143="bridge";
                        if(await Run(cmd)=="true")return;
                    }
                }catch(InvalidOperationException){}catch(COMException){}
                PostCatalog10(js.Serialize(new {hearts38=new {
                    owner=f143[1],track=f143.Length==4?f143[2]:"",op=f143.Length==4?f143[3]:"",
                    ok=false,why=why143
                }}));
                return;
            }
            ''' + marker)
    buttons = (dev / 'heart143.js').read_text(encoding='utf-8-sig').rstrip()
    ui = rewrite_between(ui, "function ask38(track=''){", "function hearts38(){", buttons + '\n')
    # The shared status line is truncated on narrow screens and is also
    # updated by the playback clock. Keep heart feedback independently visible.
    ui = sub(ui, '#heart38{margin:0 -7px;font-size:25px}', '''#heart38{margin:0 -7px;font-size:25px}
#heartNotice143{position:fixed;bottom:108px;left:50%;transform:translateX(-50%);pointer-events:none;
 z-index:48;max-width:88vw;padding:9px 16px;border-radius:12px;text-align:center;font-size:14px;
 line-height:1.5;color:#fff8fa;background:#362433f5;box-shadow:0 5px 16px #1b14272b}
body.observing7 #heartNotice143,body.locked #heartNotice143,body.bili #heartNotice143,
body[data-q="1"] #heartNotice143,#heartNotice143[hidden]{display:none}''')
    ui = sub(ui, '<footer><div id="cover"',
             '<div id="heartNotice143" role="status" aria-live="polite" aria-atomic="true" hidden></div><footer><div id="cover"')
    ui = sub(ui, "clearTimeout(timer38);owner38='';", "hideHeart143();verifyNext143=false;clearTimeout(timer38);owner38='';")
    coop = sub(coop, "$('heart38').hidden=true", "hideHeart143();$('heart38').hidden=true")
    return p, ui, coop
