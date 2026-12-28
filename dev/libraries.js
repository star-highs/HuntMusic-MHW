// Only browsing state belongs to a tab. The engine, current track, shuffled
// indices, request history and queue live for the entire panel lifetime.
(()=>{
 const pages=new Map(),artwork=new Map([[QQ,hero25.querySelector('svg')]]),main=document.querySelector('main');
 const names={ne:'网易云音乐',qq:'QQ 音乐',bi:'哔哩哔哩'};
 const buttons=[...$('services').querySelectorAll('button:not(#clientTab7)')];
 const keys=['ne','qq','bi'];
 const baseUpdate=update;
 let pending=null,identityTimer=0;
 function theme(){
  const key=library10();
  document.body.dataset.q=QQ?'1':'0';
  document.body.classList.toggle('bili',BILI);
  buttons.forEach((b,i)=>b.setAttribute('aria-pressed',keys[i]===key&&!client7.active));
  const bg=hero25.querySelector('svg');
  if(!artwork.has(QQ)){
   hero25.insertAdjacentHTML('afterbegin',backdrop25(QQ));
   artwork.set(QQ,hero25.firstElementChild)
  }
  if(artwork.get(QQ)!==bg){bg.remove();hero25.prepend(artwork.get(QQ))}
  const action=hero25.querySelector('button');
  action.textContent=BILI?'▶　打开我的收藏夹':'▶　浏览推荐歌单';
  action.onclick=()=>send(BILI?'mine':'first');
  const mine=document.querySelector('aside [data-tab=mine]');
  mine.lastChild.textContent=BILI?'我的收藏夹':'我的歌单';
  $('q').placeholder=BILI?'搜索视频、UP 主':QQ?'搜索 QQ 歌曲、歌手':'搜索歌曲、歌手';
  if(index<0)put('artist',names[key]);
  $('liveMenu').classList.toggle('qq10',QQ);
  put('liveOpen',QQ?'直播点歌':'点歌台');
  $('liveMenu').querySelector('.wishHead9 span').textContent=QQ?'QQ 音乐':'网易云　＋　B 站';
  $('q').title=QQ?'搜索 QQ 音乐':'搜索当前平台，或输入「点歌 歌名 歌手」跨平台点歌';
 }
 function leave(){
  closeHistory13();
  clearTimeout(identityTimer);
  clearTimeout(hoverTimer);clearTimeout(requestTimer);clearTimeout(slow24);
  toggleStyles(false);panel38(false);$('confirm').hidden=true;$('back').hidden=true;
  $('coopMenu').hidden=$('liveMenu').hidden=true;
  $('liveOpen').setAttribute('aria-expanded','false');
  pages.set(library10(),{cache,history8,catalog,catalogAt,account,route,
     page:pending?.page||activePage,q:$('q').value,top:pending?.top??main.scrollTop,prices24,pending24});
  shelf10.leave();
  $('heart38').hidden=true
 }
 function enter(key){
  if(!keys.includes(key)||library10()===key)return;
  leave();
  QQ=key==='qq';BILI=key==='bi';
  const saved=pages.get(key);
  pages.delete(key);
  pending=saved||{top:0};
  cache=saved?.cache||new Map();history8=saved?.history8||[];
  catalog=saved?.catalog||new Map();catalogAt=saved?.catalogAt||new Map();
  prices24=saved?.prices24||new Map();pending24=saved?.pending24||new Map();loading24=false;
  account=saved?.account??null;profile33=null;activePage=null;
  route=saved?.route||(BILI?'mine':'home');
  $('q').value=saved?.q||'';
  toastTime=0;put('msg','');$('msg').title='';
  theme();
  profile({uid:'',user:'',avatar:''});
  gate17('checking');
  redraw22()
 }
 function ready(){
  clearTimeout(identityTimer);
  const saved=pending;pending=null;
  if(!saved){
   if(BILI||QQ)navigate(BILI&&route==='home'?'mine':route,false);
   return
  }
  const p=saved.page;
  // Old, partial or failed pages need a fresh fetch. A warm full page
  // can be restored directly, including its scroll position.
  if(p&&!p.partial23&&!p.error&&Date.now()-(catalogAt.get(route)||0)<(route==='mine'?45000:120000)){
   render(p)
  }else navigate(route,false);
  if(saved.top>0){main.scrollTop=saved.top;list40()}
  if(account&&!QQ&&!BILI)sync38(account);
  mark();redraw22()
 }
 function forgetPage(){
  clearTimeout(identityTimer);clearTimeout(requestTimer);
  cache.clear();catalog.clear();catalogAt.clear();history8.length=0;
  prices24.clear();pending24.clear();
  if(!QQ&&!BILI)forget38();
  account=null;profile33=null;route=BILI?'mine':'home';$('q').value='';
  pending={top:0};
  profile({uid:'',user:'',avatar:''});
  render({route,cards:[],rows:[],error:''})
 }
 update=s=>{
  if(s.tick5||s.access17&&s.access17!=='ready')closeHistory13();
  if(s.library10){enter(s.library10);return}
  if(s.offset10!==undefined){if(!client7.active){ms24=s.offset10;display24()}return}
  if(s.background10){
   const m=s.packet10,key=s.background10,saved=pages.get(key);
   if(m.resetAccount||m.ready&&saved?.account!=null&&m.uid!==saved.account){
    if(m.resetAccount)available10.delete(key);
    if(key==='ne')forget38();
    pages.delete(key);return
   }
   if(key==='ne'&&m.hearts38){
    // A like may complete after leaving the cloud tab. Invalidate only
    // the original user's library, even if route IDs coincide.
    const r=m.hearts38;
    if(saved&&r.ok&&r.track&&r.owner===owner38){
     saved.cache.delete('mine');saved.cache.delete('list:'+r.pid);
     if(saved.route==='mine'||saved.route==='list:'+r.pid)saved.page=null
    }
    receive38({...r,background10:true})
   }
   // Receive the old page's remaining songs even while looking at a
   // different library. A matching route on another source is unrelated.
   if(m.page&&!m.page.error){
    const p=m.page;
    if(!ownsPage13(p,key,saved?.account))return;
    tagRows10(p,key);
    if(queueSource10===key)extend32(p);
    if(saved&&saved.route===p.route){
     saved.page=p;saved.cache.set(p.route,p);
     if(!p.partial23)saved.catalogAt.set(p.route,Date.now())
    }
   }
   if(webTrack&&source10(queue[index])===key&&m.seq===stream)
    baseUpdate({...m,pulse:true,ready:false,page:undefined,hearts38:undefined});
   return
  }
  if(s.page)tagRows10(s.page,library10());
  if(s.access17){
   if(s.access17==='ready')available10.add(library10());
   else if(s.access17!=='checking')available10.delete(library10());
   // A restored personal page stays behind the login gate until the first
   // account pulse verifies its owner. Never expose a prior user's cache.
   clearTimeout(identityTimer);
   if(s.access17==='ready'&&pending?.account){
    pending.verify=true;
    identityTimer=setTimeout(()=>{
     if(!pending?.verify||client7.active)return;
     forgetPage();baseUpdate({access17:'ready'});ready()
    },2000);
    return
   }
   if(pending)pending.verify=false
  }
  if(s.ready&&pending?.verify){
   if(s.uid!==pending.account)forgetPage();
   baseUpdate({access17:'ready'});ready()
  }
  if(s.resetAccount||s.ready&&account!==null&&s.uid!==account){
   clearTimeout(identityTimer);
   if(s.resetAccount)available10.delete(library10());
   if(library10()==='ne')forget38();
   if(queue.length&&source10(queue[index])!==library10()||s.ready&&pending){
    forgetPage();
    if(s.resetAccount){liveTest.cancel();return}
    ready()
   }else{
    pending=null;catalogAt.clear();prices24.clear();pending24.clear()
   }
  }
  baseUpdate(s);
  if(s.access17==='ready'&&!client7.active)ready()
 };
 theme();
 if(BILI)title25('home','',0);
 gate17('checking')
})();
