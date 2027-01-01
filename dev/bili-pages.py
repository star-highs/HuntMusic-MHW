# Keep the native list renderer, playback queue and progressive pagination.
# Only explicit actions may fetch viewing history. History never enters the
# browser's back stack, search index, or per-library page cache.
ui=sub(ui,'<button data-tab="charts"', '''<button data-tab="list:history" class="personal13" onclick="send('list:history')" title="查看观看记录，直播时请留意画面隐私"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M3 5v5h5M3.3 10A9 9 0 1 1 4 16M12 7v5l3 2"/></svg>历史记录</button><button data-tab="list:later" class="personal13" onclick="send('list:later')"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="18" height="16" rx="4"/><path d="M10 9l5 3-5 3z"/></svg>稍后再看</button><button data-tab="charts"''')
ui=sub(ui,'<button id="more"', '''<button id="older13" hidden onclick="older13()">加载更早</button><button id="more"''')
ui=sub(ui,'function navigate(x,save){',read(dev/'bili-pages.js')+'''
function navigate(x,save){
 if((biTitle13(x)||x==='list:followed'||/^list:[sf]\\d+$/.test(x))&&(!BILI||document.body.classList.contains('locked')))return;
 if(x==='list:history'&&!save)return;''')
ui=sub(ui,"if(x==='hide'){raw(x);return}","if(x==='hide'){closeHistory13();raw(x);return}")
ui=sub(ui,'if(save&&route!==x)history8.push(route);',"if(save&&route!==x&&route!=='list:history'&&!(shelf10.biliPage(route)&&shelf10.biliPage(x)))history8.push(route);")
ui=sub(ui,"const mode=route.split(':')[0],home=", "const mode=shelf10.biliPage(route)?'mine':route.split(':')[0],home=")
ui=sub(ui,'b.dataset.tab===mode',r"b.dataset.tab===(biTitle13(route)?route:BILI&&/^list:[sf]?\d+$/.test(route)?'mine':mode)")
ui=sub(ui,"list:p.title||","list:biTitle13(route)||p.title||")
ui=sub(ui,"if(index<0&&mode==='list'&&rows.length)","if(index<0&&mode==='list'&&route!=='list:history'&&rows.length)")
ui=sub(ui,'b.onpointerenter=()=>{clearTimeout(hoverTimer);',"b.onpointerenter=()=>{if(route==='list:history')return;clearTimeout(hoverTimer);")
ui=sub(ui,"$('more').hidden=true;list40(true);","personalState13(p);$('more').hidden=true;list40(true);")
ui=sub(ui,'function pageData(p){',"""function pageData(p){
 if(!ownsPage13(p,library10(),account))return;
 if(p.route!==route&&rememberFavorites143(p,library10(),cache,catalogAt))return;
 if(route==='list:history'&&p.route===route&&p.error&&!p.rows.length&&activePage?.older13&&$('older13').disabled){
  personalState13(activePage);put('state',p.error);return
 }""")
ui=sub(ui,'if(!p.error){\n if(!p.partial23)catalogAt.set', "if(!p.error&&p.route!=='list:history'){\n if(!p.partial23)catalogAt.set")
coop=sub(coop,'if(!ownsPage13(p,key,saved?.account))return;',"""if(!ownsPage13(p,key,saved?.account))return;
    if(rememberFavorites143(p,key,saved?.cache,saved?.catalogAt)){
     if(saved.route===p.route)saved.page=saved.cache.get(p.route);
     return
    }""")
coop=sub(coop,"raw('pauseweb');cancelDrag35();","closeHistory13();raw('pauseweb');cancelDrag35();")
p=sub(p,'PageError(cmd, "连接中断，请点刷新重试");','PageError(cmd=="list:historyMore"?"list:history":cmd, "连接中断，请点刷新重试");')
coop+='''
<style>
body:not(.bili) .personal13,body.locked .personal13,#older13[hidden]{display:none!important}
#older13{display:block;margin:14px auto 0;border:1px solid var(--hair);color:var(--tint);background:var(--glass);border-radius:20px;padding:8px 24px}
#older13:hover:not(:disabled){background:var(--hot);color:white}
#older13:disabled{cursor:wait;opacity:.7}
body.bili #keyHint13{flex:none}
/* Switching library/viewport must resize the sidebar without animating padding. */
body.bili aside button{transition-property:color,background-color,box-shadow,opacity,transform}
@media(max-height:850px){
 body.bili aside{padding-block:10px;gap:3px}
 body.bili aside button[data-tab]{padding-block:9px}
 body.bili aside>small{margin-block:3px}
 body.bili aside>small:last-child{padding-top:6px}
}
@media(max-height:745px){
 body.bili aside{padding-block:6px;gap:2px}
 body.bili aside button[data-tab]{padding-block:6px}
 body.bili #relay22,body.bili #openHud5{padding-block:6px;margin-block:0}
 body.bili aside>label{padding-block:4px!important}
 body.bili aside>label input{margin-top:5px!important}
}
@media(max-height:650px){
 body.bili aside>small:not(#keyHint13){display:none}
 body.bili aside button[data-tab]{padding-block:4px}
 body.bili #account,body.bili #relay22,body.bili #openHud5{padding-block:4px}
 body.bili #auth button{padding-block:3px}
}
@media(max-height:570px){
 body.bili aside{gap:1px;padding-block:4px}
 body.bili aside button[data-tab]{padding-block:3px}
}
</style>
'''
