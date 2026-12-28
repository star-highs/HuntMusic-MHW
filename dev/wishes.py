# One queue and a common request manager. QQ uses its own live search.
from wish_bridges import patches
for name, content in patches():
    (out/name).write_bytes(content)
p=sub(p,'internal class MusicSite : Form','internal partial class MusicSite : Form')
p=sub(p,'private void ResetViews()\n\t{','private void ResetViews()\n\t{\n        CloseLibraries10();')
p=sub(p,'if(enable)Live.StopForClient(this);','if(enable){Live.StopForClient(this);wishEpoch++;}')
p=sub(p,'if (cmd.StartsWith("live:", StringComparison.Ordinal))','''if(cmd.StartsWith("wish9:",StringComparison.Ordinal)){
                await RequestWish(cmd.Substring(6));
                return;
            }
            if (cmd.StartsWith("live:", StringComparison.Ordinal))''')
p=sub(p,'var session8=stop;', '''if(!target.Catalog10.qq){
            if(on&&!target.desktopKeys5)target.Tell(js.Serialize(new {
                live=new {wish9=new {ask.n,ask.by,ask.key,ask.text}}
            }));
            return;
        }
        var session8=stop;''')
# QQ retains its existing look-up. The other two use the same resolver as manual input.
a=p.index('internal async Task<object> LiveFind(')
b=p.index('private string Interface()',a)
p=p[:a]+'''internal async Task<object> LiveFind(string word){
        return await Live.QQ(word);
    }

    '''+p[b:]

# Keep the original WebView media engine and its permissions. Only the context
# used for service-specific lookups depends on the row, not the library tab.
p=sub(p,'if (site.bili)','if (site.CanReadSources10)')
p=sub(p,'Site == null || !Site.bili','Site == null || !Site.CanReadSources10',2)
p=sub(p,'if (!bili || shutting33 || base.IsDisposed || !online || access != "ready")',
        'if (!CanUse10)')
p=sub(p,'await Run("ask:" + n + ":" + what)','await SourceRun(true,"ask:" + n + ":" + what)')
p=sub(p,'await Run("got:" + n)','await SourceRun(true,"got:" + n)')
p=sub(p,'if (qq || bili || web == null || web.IsDisposed || !online || access != "ready" || !Regex.IsMatch(id,',
        'if (!CanUse10 || !Regex.IsMatch(id,')
p=sub(p,'WebView2 tab = web;', '''WebView2 tab = await SourceView(false);
        if(tab==null||tab.IsDisposed)return null;''')
p=sub(p,'tab == web && !shutting33 && access == "ready"', 'tab == Service10("ne").web && CanUse10')
# Bind retries must dispatch by ID. Never hand a numeric ID to the BV retry loop.
p=sub(p,'flag = bili;\n\t\t\tif (flag)', '''if(!qq&&cmd.StartsWith("bind:")){
                string[] fields=cmd.Split(':');
                if(fields.Length!=5)return;
                if(Bili.IsSong(fields[4])){await Bili.Again(this,cmd);return;}
                if(bili){
                    if(int.TryParse(fields[1],out var failedToken))
                        Post(js.Serialize(new {fail20=failedToken,notice="网易云未能播放，请检查账号权限或改选其他版本"}));
                    return;
                }
            }
            flag = bili;
            if (flag)''')
ui=sub(ui,r'(QQ?/^[a-zA-Z0-9]{5,32}$/:/^\d+$/)',
        r'(QQ?/^[a-zA-Z0-9]{5,32}$/:/^(?:\d{1,15}|BV[A-Za-z0-9]{10}(?:p[1-9]\d{0,3})?)$/)')
ui=sub(ui,'const add=t=>{if(t&&!t[4]','const add=t=>{if(t&&(QQ||!/^BV/.test(t[0]))&&!t[4]')
ui=sub(ui,'if(!a.dataset.standard){',"if(!a.dataset.standard&&!/^BV/.test(t[0])){")
# Show the service for each row in the mixed queue.
ui=sub(ui,'open.lastChild.textContent=song[2]',"open.lastChild.textContent=window.queueCaption9?.(song)??song[2]")
ui=sub(ui,'img-src https://*.qq.com','img-src https://*.hdslb.com https://*.biliimg.com https://*.qq.com')
ui=sub(ui,"||$('hudMenu5')?.hidden===false;", "||$('hudMenu5')?.hidden===false||$('liveMenu')?.hidden===false;")
# In the Bilibili library, numeric cloud rows use the native cloud retry path.
coop=sub(coop,"base.playAt(i);engine.dataset.standard='1'", "base.playAt(i);if(/^BV/.test(queue[i]?.[0]))engine.dataset.standard='1'")
coop=sub(coop,'whole={row:t,now:null};whole.now=queue[i]=n?piece(t,n):t',
              'whole=null;if(/^BV/.test(t[0])){whole={row:t,now:null};whole.now=queue[i]=n?piece(t,n):t}')
# Point the together/reverb packets at the track's actual service. Older peers
# still see a valid service tag and can use their normal switch prompt.
coop=sub(coop,'const base={playAt,completed,audioCommand,choose',"""const source9=t=>QQ?'qq':!t?P:/^BV/.test(t[0])?'bi':'ne';
 const base={playAt,completed,audioCommand,choose""")
coop=sub(coop,'platform:()=>P','platform:()=>source9(queue[index])')
coop=sub(coop,'together.play(P,clip(queue[index])','together.play(source9(queue[index]),clip(queue[index])')
coop=sub(coop,'together.play(P,clip(queue[i])','together.play(source9(queue[i]),clip(queue[i])')
coop=sub(coop,'mismatch=s.p!==P;',"mismatch=QQ?s.p!=='qq':s.p==='qq';")
coop=sub(coop,"t:'v',p:P,k:stream","t:'v',p:source9(t),k:stream")
a=coop.index('// 直播点歌：弹幕由 Live.cs')
end="raw('live:ready')\n})();"
b=coop.index(end,a)+len(end)
coop=coop[:a]+read(dev/'wish-rank.js')+'\n{\n'+read(dev/'wishes.js')+'\n}'+coop[b:]
coop=sub(coop,"if(liveTest.cfg.on)raw('live:off');","liveTest.cancel?.();if(liveTest.cfg.on)raw('live:off');")
coop+='<style>\n'+read(dev/'wishes.css')+'\n</style>\n'
