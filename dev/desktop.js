// The extra tab observes one Windows session. It never owns a queue or a player.
window.client7=(()=>{
 const tabs=$('services');
 tabs.insertAdjacentHTML('afterbegin','<button id="clientTab7" aria-pressed="false">云音乐客户端</button>');
 document.body.insertAdjacentHTML('beforeend',`
 <section id="clientView7" hidden>
  <img id="aura7" hidden alt="" referrerpolicy="no-referrer">
  <div class="disc7">
   <svg class="wind7" viewBox="0 0 600 600" fill="none" aria-hidden="true">
    <g stroke="currentColor" stroke-width=".85"><circle cx="300" cy="300" r="277"/>
     <circle cx="300" cy="300" r="268" stroke-dasharray="1.4 8"/>
     <path d="M50 445a288 288 0 0 0 395 104M153 52a288 288 0 0 1 396 104"/></g>
    <path fill="currentColor" d="M95 94q0 16 16 16-16 0-16 16 0-16-16-16 16 0 16-16M504 476q0 12 12 12-12 0-12 12 0-12-12-12 12 0 12-12"/>
   </svg>
   <button id="sleeve7" type="button" aria-label="放大专辑封面" disabled>
    SLEEVE_SVG<img id="art7" alt="" referrerpolicy="no-referrer" hidden>
    <svg class="zoom7" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" aria-hidden="true"><path d="M3 9V4h5m8 0h5v5M3 15v5h5m8 0h5v-5"/></svg>
   </button>
  </div>
  <div class="detail7">
   <div class="status7"><i aria-hidden="true"><b></b><b></b><b></b><b></b><b></b></i><span id="state7"></span><span id="clockSource7"></span></div>
   <h1 id="title7"></h1>
   <div class="meta7"><span id="artists7"></span><span id="album7"></span></div>
   <div class="caption7">
    <div id="words7"></div>
    <div class="track7"><div id="fill7"></div></div>
    <div class="clock7"><span id="pos7"></span><span id="forecast7" hidden><b>预计下一首</b><span id="nextTitle7"></span></span><span id="len7"></span></div>
   </div>
   <div id="hint7">在网易云音乐设置里开启系统媒体控制（SMTC），<br>播放歌曲后，这里会自动显示封面和歌词。</div>
  </div>
  <div class="foot7">
   <div class="readOnly7"><svg viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round"><rect x="2" y="3" width="20" height="14" rx="3"/><path d="M12 17v4m-4 0h8M8 10h.1M12 8v4m4-3v2"/></svg>
    <span>播放与音量由网易云控制<b>，收起后继续跟随</b></span></div>
   <div class="keyInfo7"><div id="sync7"></div><div id="keys7">Ctrl + Alt <kbd>,</kbd> 提前 <kbd>.</kbd> 延后　每次 50 ms</div></div>
   <button id="adjust7">曲目 HUD <span>›</span></button>
  </div>
  <button id="preview7" type="button" aria-label="关闭大图" hidden><img alt="专辑封面" referrerpolicy="no-referrer"><span>×</span></button>
 </section>`);
 const tab=$('clientTab7'),view=$('clientView7');
 // Mirror metadata, lyrics and calibration changes even when the mouse is still.
 new MutationObserver(redraw22).observe(view,{childList:true,subtree:true,attributes:true});
 const base={update,playAt,audioCommand,prime,prepareNext,completed};
 let savedOffset=0,delay=null,hintUntil=0;
 function showOffset(){
  put('sync7','延迟补偿 '+(delay===null?'待测':delay+' ms')+'　·　歌词微调 '+(ms24>0?'+':'')+ms24+' ms')
 }
 const oldChange=change24;
 change24=step=>{oldChange(step);if(active)showOffset()};
 let active=false,detached=false,current=null,heard=0,artVersion=0,retry=0;
 const sleeve=$('sleeve7'),preview=$('preview7'),large=preview.querySelector('img');
 sleeve.onclick=()=>{
  if(!current||$('art7').hidden)return;
  large.src=$('art7').src;preview.hidden=false;preview.focus()
 };
 function closePreview(){
  if(preview.hidden)return;
  preview.hidden=true;large.removeAttribute('src');
  if(active&&!sleeve.disabled)sleeve.focus()
 }
 preview.onclick=closePreview;
 document.addEventListener('keydown',e=>{if(e.key==='Escape')closePreview()});
 let art=null,artToken=0;
 function clearArt(){
  sleeve.disabled=true;closePreview();
  if(art?.pending){art.pending.onload=art.pending.onerror=null;art.pending.removeAttribute('src')}
  art={ticket:++artToken,asked:false,pending:null,full:'',tried:new Set()};
  for(const img of [$('art7'),$('aura7')]){img.hidden=true;img.removeAttribute('src')}
 }
 function paintArt(src){
  $('art7').src=src;$('art7').hidden=false;sleeve.disabled=false;
  $('aura7').src=src;$('aura7').hidden=false;
  if(!preview.hidden)large.src=src
 }
 function askArt(){
  if(art.asked||!current||!/^[1-9]\d{0,14}$/.test(current.id))return;
  art.asked=true;
  raw('artwork7:'+art.ticket+':'+current.id)
 }
 // Request a full-size cover once. A late CDN response can only replace its own session's preview.
 function loadArt(value){
  if(art.full||art.pending)return;
  let url;
  try{
   const u=new URL(value);
   if(!/^https?:$/.test(u.protocol)||!/^p\d+\.music\.126\.net$/.test(u.hostname)||
      u.username||u.password||u.port||!(/\.(jpe?g|png|webp)$/i.test(u.pathname)))return askArt();
   url='https://'+u.hostname+u.pathname
  }catch{return askArt()}
  if(art.tried.has(url))return;
  art.tried.add(url);
  const owner=art,image=owner.pending=new Image();
  image.referrerPolicy='no-referrer';
  image.onload=()=>{
   if(!active||!current||owner!==art)return;
   owner.pending=null;owner.full=image.src;paintArt(owner.full);
   if(!current.cover){current.cover=owner.full;client7.publish()}
  };
  image.onerror=()=>{
   if(!active||!current||owner!==art)return;
   if(image.src===url){image.src=url+'?param=1024y1024';return}
   owner.pending=null;askArt()
  };
  image.src=url
 }
 function reset(){
  raw('lystop:'+stream);stream++;current=null;
  $('forecast7').hidden=true;put('nextTitle7','');$('nextTitle7').title='';
  clearArt();$('fill7').style.width='0%';
  view.classList.remove('running7','hasTrack7');hintUntil=0;delay=null;showOffset();
  $('title7').title='';put('title7','等待网易云播放');put('artists7','');put('album7','');put('state7','云音乐客户端');put('clockSource7','只读监听');
  put('pos7','--:--');put('len7','--:--');put('words7','')
 }
 function select(on){
  if(active===on)return;
  if(on){
   if(liveTest.cfg.on)raw('live:off');
   $('liveMenu').hidden=true;$('liveOpen').setAttribute('aria-expanded',false);
   if(!coopTest.mode)raw('coop:mode:0');
   coopTest.setMode(0);panel38(false);toggleStyles(false);$('coopMenu').hidden=true;
   raw('pauseweb');cancelDrag35();clearTimeout(volTimer);discardNext();stopLocal();
   put('play','▶');put('at','0:00');$('seek').value=0;
   detached=true;savedOffset=ms24;ms24=0;display24();active=true;heard=retry=performance.now();reset();raw('watch7:on')
  }else{
   reset();active=false;ms24=savedOffset;display24();raw('watch7:off')
  }
  tab.setAttribute('aria-pressed',on);[...tabs.children].slice(1).forEach((b,i)=>b.setAttribute('aria-pressed',!on&&i===(BILI?2:QQ?1:0)));
  view.hidden=!on;document.body.classList.toggle('observing7',on);
  client7.publish();redraw22()
 }
 tab.onclick=()=>{
  if(active)return;
  if(!liveTest.cfg.on&&!coopTest.together.leading())return select(true);
  put('confirmText','切换后将停止内置播放、退出联机并关闭直播点歌。已排入本机的歌曲会保留，未完成的点歌搜索将取消。继续切换吗？');
  $('confirm').hidden=false;
  $('yes').onclick=()=>{$('confirm').hidden=true;select(true)}
 };
 tabs.addEventListener('click',e=>{if(e.target.closest('button')&&e.target!==tab)select(false)},true);
 $('adjust7').onclick=()=>$('openHud5').click();
 function receive(d){
  if(!active)return;
  heard=performance.now();
  if(d.state!=='track'){
   if(current)reset();
   return
  }
  if(current&&d.serial<current.serial)return;
  if(!current||d.serial!==current.serial||current.id&&d.id!==current.id){
   if(current)reset();
   put('title7',d.title);$('title7').title=d.title;
   redraw22()
  }
  put('artists7',d.artist);put('album7',d.album);
  if(d.nextTitle!==current?.nextTitle||d.nextArtist!==current?.nextArtist){
   const label=d.nextTitle?[d.nextTitle,d.nextArtist].filter(Boolean).join(' · '):'';
   put('nextTitle7',label);$('nextTitle7').title=label;$('forecast7').hidden=!label;
   redraw22()
  }
  if(d.artist!==current?.artist)$('artists7').title=d.artist||'';
  if(d.album!==current?.album)$('album7').title=d.album||'';
  if(d.id&&!current?.id)put('words7','');
  let cover=current?.cover||'';
  if(d.art){
   raw('cover7:'+d.art);cover='client7:'+(++artVersion);
   if(!art.full)paintArt(d.preview?'data:image/jpeg;base64,'+d.preview:'data:image/png;base64,'+d.art)
  }
  current={...d,cover};delete current.art;delete current.preview;
  if(/^[1-9]\d{0,14}$/.test(d.id)&&!art.full&&!art.pending){
   if(d.picture)loadArt(d.picture);else askArt()
  }
  if(!view.classList.contains('hasTrack7'))view.classList.add('hasTrack7');
  view.classList.toggle('running7',d.playing);
  put('state7',d.playing?'正在播放':'已暂停');put('clockSource7',d.timing==='smtc'?'系统时间线':d.timing==='bar'?'进度条校时':'进度估算');
  put('pos7',(d.timing==='estimated'?'≈ ':'')+stamp(d.at));put('len7',d.len?stamp(d.len):'--:--');
  $('fill7').style.width=(d.len?Math.max(0,Math.min(100,d.at*100/d.len)):0)+'%';
  if(/^\d{1,15}$/.test(d.id)){
   raw('lytime7:'+stream+':'+Math.round(1000*d.at)+':'+(+d.playing)+':'+d.id+':'+d.sample)
  }else put('words7','等待匹配曲目')
 }
 update=s=>{
  if(s.desktop7){receive(s.desktop7);return}
  if(s.artwork7){
   const {ticket,trackId,picture}=s.artwork7;
   if(active&&ticket===art.ticket&&trackId===current?.id)loadArt(picture);
   return
  }
  if(s.offset7!==undefined||s.delay7!==undefined){
   if(active){
    if(s.offset7!==undefined){
     ms24=s.offset7;display24();
     if(s.hot7){hintUntil=performance.now()+1600;client7.publish()}
    }
    if(s.delay7!==undefined)delay=s.delay7;
    showOffset()
   }
   return
  }
  if(active){
   if(s.live&&typeof s.live==='object'){
    if(s.live.state){
     if(s.live.state.on)raw('live:off');
     else base.update({live:{state:s.live.state}})
    }
    return
   }
   if(s.coop||s.bili)return;
   if('line11'in s&&current?.id)put('words7',s.line11);
   if(s.mediaKey||s.pulse||s.ready||s.resetAccount||s.access17||s.take||s.stage23!==undefined)return
  }
  base.update(s)
 };
 completed=()=>{if(!active)return base.completed()};
 playAt=i=>{if(!active){detached=false;return base.playAt(i)}};
 audioCommand=x=>active ? /^(song:|(?:one|order|shuffle|prev|next|play)$)/.test(x) : base.audioCommand(x);
 prime=t=>{if(!active)return base.prime(t)};
 prepareNext=()=>{if(!active)return base.prepareNext()};
 function tick(){
  if(!active)return;
  const now=performance.now();
  if(now-heard>2200&&current)reset();
  if(now-retry>3500&&(!current||now-heard>3200)){
   retry=now;
   if(now-heard>3200)raw('watch7:off');
   raw('watch7:on')
  }
 }
 return {get hint(){
  if(!active||performance.now()>=hintUntil)return '';
  return ms24===0?'歌词微调已复位':(ms24>0?'歌词提前 ':'歌词延后 ')+Math.abs(ms24)+' ms'
 },get suspended(){return active||detached},get active(){return active},get current(){return current},tick,publish(){}}
})();
