// Request history and playback are separate. Only a confirmed choice can
// consume a place in the priority queue. Manual and chat requests share FIFO.
(()=>{
 const base={update,send,playAt,resetAccount};
 const EACH=2,ALL=20,list=[],work=[];
 let cfg={room:'',on:false,phase:'off'},next=0,running=null,timeout,bad=0,selected=null;

 const id=t=>String(t?.[0]||'').replace(/^(BV\w{10})p\d+$/,'$1');
 const isVideo=t=>!!t&&source10(t)==='bi';
 const source=t=>source10(t)==='qq'?'QQ 音乐':isVideo(t)?'B 站':'网易云';
 window.queueCaption9=t=>source(t)+' · '+t[2];
 const name=t=>t[1]+(t[2]?' · '+t[2]:'');
 const blocked=()=>window.client7?.active||document.body.classList.contains('locked')&&!queue.length&&!running&&!work.length;
 const queued=x=>x.state==='wait'||x.state==='sent'&&Date.now()-x.at<300000;
 const waiting=()=>list.filter(queued);
 const ahead=k=>priority38.some(i=>id(queue[i])===k);
 const say={search:'正在匹配',pick:'待选择',wait:'等待播放',sent:'已交给带歌的玩家',now:'正在播放',done:'已播放',gone:'已移除',same:'已在队列中',many:'已点满 2 首',full:'点歌已满',none:'未找到',slow:'搜索失败',fail:'播放失败',cancel:'已取消'};
 const panel=$('liveOpen')||document.createElement('button');
 panel.id='liveOpen';panel.textContent='点歌台';panel.setAttribute('aria-expanded','false');panel.setAttribute('aria-controls','liveMenu');
 $('coopOpen').before(panel);
 document.querySelector('header').insertAdjacentHTML('beforeend',
  '<section class="wish9" id="liveMenu" hidden aria-label="点歌台">'+
  '<div class="wishHead9"><b>点歌台</b><span>网易云　＋　B 站</span><button id="wishClose9" aria-label="关闭点歌台">×</button></div>'+
  '<div class="line"><input id="wishText9" maxlength="80" aria-label="歌名、歌手或 BV 号" autocomplete="off" placeholder="歌名 歌手，或 BV 号"><button id="wishChoose9">选版本</button><button id="wishGo9">点歌</button></div>'+
  '<div class="note" id="wishHint9">输入歌名和歌手自动匹配，也可加前缀「网易云」或「B站」。</div>'+
  '<div id="wishChoices9" hidden></div>'+
  '<div class="wishSub9"><b>直播点歌</b><small id="liveState"></small></div>'+
  '<div class="line"><input id="liveRoom" maxlength="120" placeholder="哔哩哔哩直播间号或链接" autocomplete="off" aria-label="哔哩哔哩直播间号或链接"><button id="liveGo">开启</button></div>'+
  '<div class="note">弹幕发送「点歌 歌名 歌手」。每位观众最多等待 2 首，全场 20 首。</div>'+
  '<div class="note" id="liveNote"></div><div class="wishSub9"><b>点歌记录</b><small id="wishCount9"></small></div><div id="liveRows"></div></section>');
 const menu=$('liveMenu'),field=$('wishText9');
 const hint='输入歌名和歌手自动匹配，也可加前缀「网易云」或「B站」。';
 function show(open){
  menu.hidden=!open;panel.setAttribute('aria-expanded',open);
  if(open){
   toggleStyles(false);
   if(!cfg.room&&BILI&&account)raw('live:mine:'+account);
   if(!cfg.on)$('liveRoom').value=$('liveRoom').value||cfg.room||'';
   settle();paint();menu.scrollTop=0;
   (QQ?$('liveRoom'):field).focus()
  }
  redraw22()
 }
 panel.onclick=()=>show(menu.hidden);
 $('wishClose9').onclick=()=>show(false);
 document.addEventListener('pointerdown',e=>{if(!menu.hidden&&!e.target.closest('#liveMenu,#liveOpen'))show(false)});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!menu.hidden)show(false)});
 function go(){
  if(blocked())return;
  if(cfg.on){cfg={...cfg,on:false,phase:'off'};cancel(true);raw('live:off');return}
  const v=$('liveRoom').value.trim(),room=/^\d{1,12}$/.test(v)?v:/live\.bilibili\.com\/(?:h5\/|blanc\/)?(\d{1,12})/.exec(v)?.[1];
  if(!room){put('liveState','请填写直播间号或链接');redraw22();return}
  raw('live:on:'+room)
 }
 $('liveGo').onclick=go;
 $('liveRoom').onkeydown=e=>{if(!e.isComposing&&e.key==='Enter'&&!cfg.on)go()};
 function manual(choose){
  if(QQ||blocked())return;
  const text=field.value.trim();
  if(!wishRank.parse(text).query){put('wishHint9','请输入歌名或 BV 号');field.focus();redraw22();return}
  selected=null;
  request({text,by:'我',manual:true,choose});
  field.select()
 }
 $('wishGo9').onclick=()=>manual(false);
 $('wishChoose9').onclick=()=>manual(true);
 field.onkeydown=e=>{if(!e.isComposing&&e.key==='Enter')manual(false)};
 $('q').title='搜索当前平台，或输入「点歌 歌名 歌手」跨平台点歌';
 send=x=>{
  if(!QQ&&!blocked()&&/^search:点歌(?:[\s:：,，]|$)/.test(x)){
   show(true);field.value=x.slice(7);manual(false);return
  }
  return base.send(x)
 };

 function add(m){
  const x={n:++next,at:Date.now(),manual:!!m.manual,by:m.by||'观众',key:m.key||m.by,text:m.text||'',
    choose:!!m.choose,state:'search',id:'',title:'',note:'',own:false};
  list.push(x);
  // Preserve active, waiting and in-flight rows even under repeated spam.
  while(list.length>80){
   let i=list.findIndex(y=>!queued(y)&&!['search','now','pick'].includes(y.state));
   if(i<0)i=list.findIndex(y=>y.state==='pick');
   if(i<0)break;
   if(list[i]===selected)selected=null;
   list.splice(i,1)
  }
  return x
 }
 function request(m){
  if(blocked())return;
  const x=add(m),w=waiting();
  if(!x.manual&&w.filter(y=>!y.manual&&y.key===x.key).length>=EACH)x.state='many';
  else if(work.length>=40||w.length>=ALL)x.state='full';
  else {work.push(x);pump()}
  paint()
 }
 function pump(){
  if(running||blocked())return;
  while(work.length){
   const x=work.shift(),q=wishRank.parse(x.text);
   if(x.state!=='search')continue;
   if(!q.query||Date.now()-x.at>300000){x.state='cancel';continue}
   running=x;
   timeout=setTimeout(()=>result({n:x.n}),13500);
   raw('wish9:'+JSON.stringify({n:x.n,...q}));return
  }
 }
 function result(r){
  if(blocked()||!running||r.n!==running.n)return;
  const x=running;running=null;clearTimeout(timeout);
  if(r.failed?.length)x.note=r.failed.join('、')+' 未响应';
  if(r.busy)x.note='搜索繁忙，请重试';
  resolve(x,r.rows);pump()
 }
 function cancel(liveOnly=false){
  for(const x of work)if(!liveOnly||!x.manual)x.state='cancel';
  for(let i=work.length-1;i>=0;i--)if(work[i].state==='cancel')work.splice(i,1);
  if(running&&(!liveOnly||!running.manual)){running.state='cancel';running=null;clearTimeout(timeout)}
  if(!liveOnly){selected=null;show(false)}
  paint();pump()
 }
 function resolve(x,rows){
  if(!Array.isArray(rows)||!rows.length&&x.note){x.state='slow';paint();return}
  const r=wishRank.rank(x.text,rows);
  if(x.choose||!r.pick){
   x.choices=r.choices;
   x.state=x.choices.length?'pick':'none';
   x.note=[x.choose&&r.choices.some(idOK)?'请选择要播放的版本':r.reason,x.note].filter(Boolean).join(' · ');
   if(x.manual&&x===list.findLast(y=>y.manual))selected=x.choices.length?x:null
  }else{
   x.note=[r.reason.split(' · ')[0],x.note].filter(Boolean).join(' · ');
   x.backup=r.backup?.slice(0,isVideo(r.backup)?8:7);
   accept(x,r.pick)
  }
  paint()
 }
 // Also accept already-resolved packets from the original live bridge.
 function take(m){
  if(window.client7?.active)return;
  const x=add(m);
  if(m.qq10){
   const row=m.rows?.find(t=>t&&!t[4]&&/^[a-zA-Z0-9]{5,32}$/.test(t[0]));
   if(row){qqRows10.add(row);accept(x,row)}else x.state=m.rows?'none':'slow';
   paint();return
  }
  resolve(x,m.rows)
 }
 function accept(x,t){
  if(blocked()||!idOK(t)||!['search','pick'].includes(x.state))return;
  if(x===selected)selected=null;
  x.choices=null;x.id=id(t);x.title=name(t);x.source=source(t);
  settle();
  const w=waiting();
  if(x.id===id(queue[index])&&(local||webTrack)||w.some(y=>y.id===x.id)||ahead(x.id))x.state='same';
  else if(w.length>=ALL)x.state='full';
  else if(!x.manual&&w.filter(y=>!y.manual&&y.key===x.key).length>=EACH)x.state='many';
  else{
   // One request is one song, including when its video has more parts.
   const row=t.slice(0,isVideo(t)?8:7);if(qqRows10.has(t))qqRows10.add(row);if(isVideo(t))row[7]=-1;
   const fresh=!queue.some(y=>id(y)===x.id);
   x.own=!x.manual&&fresh;
   if(!fresh)x.backup=null;
   const guest=coopTest.mode===1&&!coopTest.mismatch&&coopTest.together.state&&!coopTest.together.leading()&&coopTest.together.alive(coopTest.together.state.o);
   if(!guest&&index>=0&&!local&&!webTrack&&x.id===id(queue[index]))playAt(index);
   else enqueue38(row,true);
   if(guest){x.state='sent';x.sent=true;x.own=false}
   else{
    x.state='wait';
    if(index>=0&&!local&&!webTrack&&priority38.length)audioCommand('next');
    settle();
    notice('点歌 · '+x.title)
   }
  }
  x.at=Date.now()
 }
 function removeOwned(x){
  if(!x.own||ahead(x.id))return;
  const i=queue.findIndex(t=>id(t)===x.id);
  if(i<0||i===index)return;
  const r=queueRoute;remove38(i);queueRoute=r
 }
 function settle(){
  if(window.client7?.active)return;
  const now=id(queue[index]);
  let changed=false;
  for(const x of list){
   const state=x.state;
   if(state==='sent'){if(x.id===now)x.state='now'}
   else if(state==='now'&&x.id!==now){x.state='done';removeOwned(x)}
   else if(state==='wait'){
    if(x.id===now)x.state='now';else if(!ahead(x.id))x.state='gone'
   }
   changed=changed||state!==x.state
  }
  if(changed)paint()
 }
 function tick(){
  if(window.client7?.suspended||blocked()){bad=0;return}
  settle();
  const x=list.find(y=>y.state==='now'&&!y.sent);
  // A detached engine can stop without an error callback. Only an active
  // attempt may recover. Login, cancellation and terminal stops stay stopped.
  bad=x&&watch13&&!local&&!webTrack&&index>=0?bad+1:0;
  if(bad>=3){bad=0;failed13(stream,'当前音源未能播放')}
 }
 function recover(next){
  const x=list.find(y=>y.state==='now'&&!y.sent&&y.id===id(queue[index]));
  if(!x){next();return}
  if(x.backup&&queueRoute!=='coop'&&!queue.some(t=>id(t)===id(x.backup))&&!waiting().some(y=>y.id===id(x.backup))){
   const alt=x.backup.slice();x.backup=null;
   if(isVideo(alt))alt[7]=-1;
   const prev=x.source;
   x.id=id(alt);x.source=source(alt);x.title=name(alt);
   x.note=prev+' 无法播放，已换源';
   queue[index]=alt;
   if(random32)random32.ids=new Set(random32.tracks.map(i=>queue[i][0]));
   playAt(index);paint();return
  }
  x.state='fail';
  next();
  removeOwned(x);paint()
 }
 playAt=i=>{bad=0;const r=base.playAt(i);settle();return r};
 resetAccount=()=>{cancel();list.length=0;return base.resetAccount()};
 update=s=>{
  if(s.wish9){result(s.wish9);return}
  if(s.resetAccount)cancel();
  if(s.live&&typeof s.live==='object'){
   const m=s.live;
   if(m.state){
    if(!m.state.on||cfg.room&&m.state.room!==cfg.room)cancel(true);
    cfg=m.state;paint()
   }
   if(m.own&&!cfg.room&&!$('liveRoom').value)$('liveRoom').value=m.own;
   if(m.wish9&&cfg.on)request(m.wish9);
   if(m.song)take(m.song);
   if(m.tick&&cfg.on)tick();
   return
  }
  base.update(s)
 };
 setInterval(()=>{
  if(blocked())return;

  // Manual requests need failure handling even when live polling is off.
  if(!cfg.on)tick()
 },1000);

 function choose(x){
  selected=x;paint();menu.scrollTop=0
 }
 function drawChoices(){
  const box=$('wishChoices9'),x=selected;
  box.hidden=!x||x.state!=='pick';box.replaceChildren();
  if(box.hidden)return;
  const head=document.createElement('div'),b=document.createElement('b'),close=document.createElement('button');
  head.className='wishSub9';b.textContent=x.by+' · '+x.text;close.textContent='稍后选';close.onclick=()=>choose(null);
  head.append(b,close);box.append(head);
  const note=document.createElement('div');note.className='note';note.textContent=x.note;box.append(note);
  const modes=document.createElement('div');let rows=document.createElement('div');
  modes.className='wishSort9';rows.className='versions9';
  const byRank=(a,b)=>(a[8]?.rank||0)-(b[8]?.rank||0);
  const groups=[['智能排序',x.choices],['网易云原序',x.choices.filter(t=>!isVideo(t)).sort(byRank)],
                ['B 站原序',x.choices.filter(isVideo).sort(byRank)]];
  const choices10=new Map();
  function display(mode){
   if(mode===x.mode&&rows.childElementCount)return;
   x.mode=mode;
   for(const b of modes.children)b.setAttribute('aria-pressed',b.dataset.mode===mode);
   const old=rows;rows=old.cloneNode(false);
   const tracks=groups.find(g=>g[0]===mode)[1];
   for(const t of tracks){
    if(choices10.has(t)){rows.append(choices10.get(t));continue}
    const button=document.createElement('button'),art=document.createElement('i'),title=document.createElement('b'),artist=document.createElement('small'),tag=document.createElement('span');
    const meta=t[8]||{},detail=[t[2],meta.album].filter(Boolean).join(' · ');
    const alias=meta.names?.find(s=>s.length<40&&x.text.includes(s)&&!t[1].includes(s));
    title.textContent=t[1]+(alias?'（'+alias+'）':'');artist.textContent=detail;
    tag.textContent=source(t)+(meta.rank?' #'+meta.rank:'')+'\n'+(meta.blocked||t[3]||'');
    button.title=[title.textContent,detail,meta.blocked].filter(Boolean).join(' · ');
    button.disabled=!idOK(t);
    button.append(art,title,artist,tag);
    button.onclick=()=>{x.note='手动选择';accept(x,t);paint()};rows.append(button);
    choices10.set(t,button);thumb38(art,t)
   }
   old.replaceWith(rows);redraw22()
  }
  for(const [mode,tracks] of groups){
   if(!tracks.length)continue;
   const b=document.createElement('button');
   b.textContent=b.dataset.mode=mode;
   b.onclick=()=>display(mode);modes.append(b)
  }
  box.append(modes,rows);display(x.mode||groups[0][0])
 }
 function paint(){
  const count=waiting().length,picks=list.filter(x=>x.state==='pick').length;
  put('liveOpen',picks?'待选 · '+picks:count?'点歌台 · '+count:'点歌台');
  panel.classList.toggle('active',!!(picks||cfg.on));
  if(menu.hidden){redraw22();return}
  put('liveState',{off:'未开启',wait:'正在连接…',ok:'已连接 · '+(cfg.title||cfg.room)+(cfg.airing?'':'（未开播）'),again:'正在重连…',none:'没有找到这个直播间'}[cfg.phase]||'');
  $('liveRoom').disabled=cfg.on;if(cfg.on)$('liveRoom').value=cfg.room||'';
  put('liveGo',cfg.on?'关闭':'开启');
  put('liveNote',order==='one'?'单曲循环中，手动切歌可播放点歌队列。':'');
  put('wishCount9',count+' 首排队　'+picks+' 首待选');
  const latest=list.slice().reverse().find(x=>x.manual);
  put('wishHint9',latest?[say[latest.state],latest.title||latest.text,latest.state!=='pick'&&latest.note].filter(Boolean).join(' · '):hint);
  if($('wishChoices9').shown!==selected){drawChoices();$('wishChoices9').shown=selected}
  const box=$('liveRows');
  const recent=[...list].reverse().sort((a,b)=>(b.state==='pick')-(a.state==='pick'));
  historyRows10(box,recent,x=>{
   const r=document.createElement('div'),b=document.createElement('b'),e=document.createElement('em'),t=document.createElement('small');
   r.className='row';b.textContent=b.title=x.title||x.text;e.textContent=say[x.state]||'';
   t.textContent=t.title=[x.by,x.source,x.note].filter(Boolean).join(' · ');
   if(x.title&&x.text)t.title+='　点歌 '+x.text;
   if(x.state==='pick'){
    const act=document.createElement('button');act.textContent='选版本';act.onclick=()=>choose(x);
    const skip=document.createElement('button');skip.textContent='跳过';skip.onclick=()=>{x.state='cancel';x.choices=null;if(x===selected)selected=null;paint()};
    e.replaceChildren(act,skip)
   }
   r.append(b,e,t);return r
  });
  redraw22()
 }
 window.liveTest={take,tick,settle,cancel,recover,get list(){return list},get cfg(){return cfg}};
 raw('live:ready')
})();
