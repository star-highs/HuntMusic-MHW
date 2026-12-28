# The original renderer specialized strings and installed handlers just once
# for the startup site. Use one renderer and bind browsing state at run time.
def rewrite_between(text,start,end,value):
    i=text.index(start)
    j=text.index(end,i+len(start))
    return text[:i]+value+text[j:]

ui=sub(ui,'const QQ=INIT_QQ;',r'''let QQ=INIT_QQ,BILI=INIT_BILI,queueSource10='';
const library10=()=>QQ?'qq':BILI?'bi':'ne';
const qqRows10=new WeakSet(),qqPages10=new WeakSet(),available10=new Set();
function tagRows10(p,key){
 if(key==='qq'&&p.rows&&!qqPages10.has(p.rows)){
  for(const t of p.rows)if(Array.isArray(t))qqRows10.add(t);
  qqPages10.add(p.rows)
 }
 return p
}
function source10(t){
 if(!t)return library10();
 return qqRows10.has(t)?'qq':/^BV[A-Za-z0-9]{10}(?:p[1-9]\d{0,3})?$/.test(t[0])?'bi':'ne'
}
const label10=()=>BILI?'哔哩哔哩':QQ?'QQ 音乐':'网易云';
''')
ui=sub(ui,"if(!QQ)cards([[","if(!QQ&&!BILI)cards([[")
ui=sub(ui,"function service(to){if(to!==QQ)","function service(to){if(BILI||to!==QQ)")
ui=sub(ui,r"search:.+|list:\d+)$",r"search:.+|list:\w+)$")
ui=sub(ui,"const cache=new Map(),history8=[]","let cache=new Map(),history8=[]")
ui=sub(ui,"const catalogAt=new Map()","let catalogAt=new Map()")
ui=sub(ui,"const prices24=new Map()","let prices24=new Map()")
ui=sub(ui,"const idOK=t=>t&&!t[4]&&(QQ?", "const idOK=t=>t&&!t[4]&&(source10(t)==='qq'?")
ui=sub(ui,'if(t&&(QQ||!/^BV/.test(t[0]))','if(t&&!BILI&&source10(t)===library10()')
ui=sub(ui,'if(QQ||String(uid','if(QQ||BILI||String(uid')
ui=sub(ui,'if(r.track){\n   notice(', 'if(r.track&&!r.background10){\n   notice(')
ui=sub(ui,"function hearts38(){\n if(QQ)return;","function hearts38(){\n if(QQ||BILI)return;")
ui=sub(ui,"function heartButton38(b,t){","function heartButton38(b,t){\n b.className='heart38';")
ui=sub(ui,"b.className='heart38';b.classList.toggle(","b.classList.toggle(")
ui=sub(ui,'b.hidden=QQ||!t||','b.hidden=QQ||BILI||!t||source10(t)!=="ne"||')
ui=sub(ui,"if(x==='refresh'&&!QQ&&account)","if(x==='refresh'&&!QQ&&!BILI&&account)")
ui=sub(ui,"function pageData(p){\n extend32(p);","function pageData(p){\n if(queueSource10===library10())extend32(p);")
ui=sub(ui,"function render(p){","function render(p){tagRows10(p,library10());")
ui=sub(ui,"priority38=[];pagePrefix8=rows.map", "priority38=[];queueSource10=library10();pagePrefix8=rows.map")
ui=sub(ui,"function prime(t){if(QQ){","function prime(t){if(source10(t)==='qq'){")
ui=sub(ui,"function prepareNext(){if(QQ)return;", "function prepareNext(){")
ui=sub(ui,"if(lyricStyle&&queue[n]&&index!==n)","if(lyricStyle&&queue[n]&&index!==n&&source10(queue[n])!=='qq')")
ui=sub(ui,"if(QQ&&webTrack&&!webSeen&&phase23)","if(source10(queue[index])==='qq'&&webTrack&&!webSeen&&phase23)")
ui=sub(ui,"+(QQ?':'+stream:'')","+(source10(queue[index])==='qq'?':'+stream:'')")
ui=sub(ui,"if(!QQ&&local&&lyricStyle","if(local&&lyricStyle")
ui=sub(ui,"if(QQ){\n  index=i;local=false;", """const src=source10(t);
 raw('track10:'+src+':'+token);
 if(src==='qq'){
  // A new QQ track replaces a local Audio element. Tab navigation never enters here.
  if(local){clearEvents(engine);dispose(engine);engine=new Audio();adjust(engine)}
  clearTimeout(forwardTimer);clearTimeout(hotTimer);primeTag23='';
  index=i;local=false;""")
ui=sub(ui,"function webUpdate(s){","function webUpdate(s){\n const QQ=source10(queue[index])==='qq';")
ui=sub(ui,"const next=n>=0&&idOK(queue[n])?queue[n][0]:'';","const next=n>=0&&idOK(queue[n])&&source10(queue[n])==='qq'?queue[n][0]:'';")
ui=sub(ui,"if(document.body.classList.contains('locked'))return;", "if(document.body.classList.contains('locked')&&index<0)return;")
ui=sub(ui,"document.querySelectorAll('main,aside,footer').forEach(n=>n.inert=on);","document.querySelectorAll('main,aside').forEach(n=>n.inert=on);")
ui=sub(ui,"panel38(false);forget38()}else if(QQ){put('msg','QQ 音乐');navigate('home',false);}","panel38(false)}else if(QQ)put('msg','QQ 音乐');")
ui=sub(ui,"'用网易云音乐 App 扫码，确认后自动进入':'网易云音乐'","(QQ?'请在下方选择 QQ 或微信登录':'用'+label10()+' App 扫码，确认后自动进入'):label10()")
ui=sub(ui,"'请在网易云官方页面完成登录'","'请在'+label10()+'官方页面完成登录'")
ui=sub(ui,"'登录网易云音乐，听你的歌单和日推'","'登录'+label10()+(BILI?'，听你的收藏夹':'，听你的歌单和日推')")
ui=sub(ui,"'退出此播放器中的网易云账号？'","'退出此播放器中的'+label10()+'账号？'")
ui=sub(ui,"'登录网易云'","'登录'+label10()",3)
ui=sub(ui,"'ID '+s.uid:'网易云音乐'","'ID '+s.uid:label10()")
ui=sub(ui,"s.vip24==='vip'?'✦ VIP 会员'","s.vip24==='vip'?(BILI?'✦ 大会员':'✦ VIP 会员')")
ui=sub(ui,"put('artist','网易云音乐');route=","put('artist',label10());route=")
ui=sub(ui,"mine:'我的歌单',daily:","mine:BILI?'我的收藏夹':'我的歌单',daily:")
ui=sub(ui,"list:p.title||'歌单歌曲'", "list:p.title||(BILI?'收藏夹':'歌单歌曲')")
ui=sub(ui,"mode==='daily'?'当前账号 · 今日推荐'", "mode==='daily'?(BILI?'音乐区推荐':'当前账号 · 今日推荐')")
ui=sub(ui,"'已加载 '+p.rows.length+(p.total?' / '+p.total:'')+' 首 · 可以开始播放'","'已加载 '+p.rows.length+(p.total?' / '+p.total:'')+(BILI?' 个 · 可以开始播放':' 首 · 可以开始播放')")

# Install the existing episode and retry hooks once, dispatch per row.
coop=sub(coop,"const BILI=INIT_BILI;","")
coop=rewrite_between(coop," if(!BILI)return;"," const base={playAt,completed,audioCommand,prepareNext", """ document.body.classList.toggle('bili',BILI);
""")
coop=sub(coop,"resetAccount,prime,enqueue38,thumb38};","resetAccount,prime,enqueue38,thumb38,badge24};")
coop=sub(coop," sync38=()=>{};","")
coop=sub(coop,"base.title25(mode,title,count);put('edition25'", "base.title25(mode,title,count);if(!BILI)return;put('edition25'")
coop=sub(coop,"const count=row=>row[7]===-1?1:", "const count=row=>source10(row)!=='bi'||row[7]===-1?1:")
coop=sub(coop,"if(/^BV/.test(queue[i]?.[0]))engine.dataset.standard", "if(source10(queue[i])==='bi')engine.dataset.standard")
coop=sub(coop,"whole=null;if(/^BV/.test(t[0]))","whole=null;if(source10(t)==='bi')")
coop=sub(coop,"prime=t=>{hoverTimer=setTimeout(()=>base.prime(t),250)};", "prime=t=>{if(source10(t)==='bi')hoverTimer=setTimeout(()=>base.prime(t),250);else base.prime(t)};")
coop=sub(coop,"const t=order==='one'?null:upNext();if(!t||t===queue[index])return;", """const t=order==='one'?null:upNext();if(!t||t===queue[index])return;
  if(source10(t)!=='bi')return base.prepareNext();""")
coop=sub(coop,"badge24=(el,t)=>{\n  const n=t?count(t):1", """badge24=(el,t)=>{
  if(!t||source10(t)!=='bi'){el.onclick=null;return base.badge24(el,t)}
  const n=t?count(t):1""")
coop=sub(coop,"planFees24=scanFees24=()=>{};","")
coop=sub(coop,"if(fresh)navigate(route==='home'?'mine':route,false)","")
coop=sub(coop,"const fresh=s.access17==='ready',lost=", "const lost=")
coop=sub(coop,"$('grid').replaceChildren();render({route:'home',rows:[],cards:[],error:''})","if(BILI)render({route:'home',rows:[],cards:[],error:''})")
coop=sub(coop,"const P=BILI?'bi':QQ?'qq':'ne',NAMES=", "const NAMES=")
coop=sub(coop,"const source9=t=>QQ?'qq':!t?P:/^BV/.test(t[0])?'bi':'ne';","const source9=source10;")
coop=sub(coop,"mismatch=QQ?s.p!=='qq':s.p==='qq';","mismatch=s.p==='qq'?!available10.has('qq'):!available10.has('ne')&&!available10.has('bi');")
coop=sub(coop,"P==='ne'","library10()==='ne'",3)
coop=sub(coop,"queue=[s.song,...s.up];index=0;", """queue=[s.song,...s.up];index=0;
  if(s.p==='qq')qqRows10.add(s.song);
  for(const t of s.up)if(!idOK(t)&&/^[a-zA-Z0-9]{5,32}$/.test(t[0]))qqRows10.add(t);""")
coop=sub(coop,"post({t:'add',song:clip(t),first:", "post({t:'add',p:source10(t),song:clip(t),first:")
coop=sub(coop,"const t=clip(m.song);if(!idOK(t)", "const t=clip(m.song);if(m.p==='qq'||!m.p&&QQ)qqRows10.add(t);if(!idOK(t)")

coop+="""<style>
#liveMenu.qq10>.line:has(#wishText9),#liveMenu.qq10>#wishHint9{display:none}
body.locked:not(.observing7) #gate17{bottom:98px}
body.locked:not(.observing7) footer{z-index:7}
</style><script>
"""+read(dev/'libraries.js')+"\n</script>\n"
exec(read(dev/'library_host.py'))
