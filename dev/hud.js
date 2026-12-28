(()=>{
 const defaults=[1,97,646,100,0,100,100,127];
 let [on,x,y,scale,details,lyricSize,lyricOpacity,fields]=Object.assign(defaults.slice(),'INIT_HUD5'.split(',').map(Number));
 const icon='<svg aria-hidden="true" viewBox="0 0 24 24"><rect x="2" y="4" width="20" height="14" rx="3"/><path d="M8 21h8M12 18v3M7 10v2m3-5v8m4-6v4m3-3v2"/></svg>';
 const labels=['封面','歌名','歌手','来源','播放时间','进度条','下一首'];
 $('source5').insertAdjacentHTML('afterend','<button id="openHud5" aria-controls="hudMenu5" aria-expanded="false">'+icon+'曲目 HUD<span aria-hidden="true">›</span></button>');
 document.body.insertAdjacentHTML('beforeend',`
  <section id="hudMenu5" hidden aria-label="曲目 HUD">
   <div class="row5"><b>${icon}曲目 HUD</b><button id="closeHud5">完成</button></div>
   <label class="option5"><span>播放时显示 <kbd>Ctrl + Alt + H</kbd></span><input type="checkbox" id="enabled5"></label>
   <label class="option5"><span>始终展开　<small>关闭后，换歌 3 秒后收起详情</small></span><input type="checkbox" id="details5"></label>
   <div class="row5" id="fieldHead5">显示内容<small id="fieldTip5"></small></div>
   <div id="fields5" role="group" aria-label="显示内容">
    ${labels.map((name,i)=>'<label><input type="checkbox" value="'+(1<<i)+'">'+name+'</label>').join('')}
   </div>
   <div id="stage5"><div id="marker5" role="button" tabindex="0" aria-label="拖动或按方向键调整曲目位置"></div></div>
   <div class="row5" id="caption5"><span>拖动卡片定位，方向键微调</span><span id="viewSize5"></span></div>
   <div id="ranges5"></div>
   <div class="row5"><button id="restore5">恢复默认位置和大小</button><span id="hudError5"></span></div>
  </section>`);
 $('go30').insertAdjacentHTML('afterend',`
  <section id="lyricControls5">
   <div id="lyricRanges5"></div>
   <div class="sample5"><span id="previewLyrics5">弦月听风</span><button id="resetLyrics5">复位</button></div>
   <span id="lyricError5"></span>
  </section>`);
 const menu=$('hudMenu5'),stage=$('stage5'),marker=$('marker5');
 for(const [id,name,min,max] of [['hx','水平',0,9999],['hy','垂直',0,9999],['hs','缩放',60,175],['ls','歌词大小',60,160],['lo','不透明度',0,100]]){
  $(id[0]==='h'?'ranges5':'lyricRanges5').insertAdjacentHTML('beforeend','<label class="range5" for="'+id+'">'+name+'<input type="range" id="'+id+'" min="'+min+'" max="'+max+'"><output id="'+id+'v"></output></label>')
 }
 const clamp=(n,max,min=0)=>Math.max(min,Math.min(max,Math.round(n)));
 let width=1920,height=1080,drag=null;
 const choices=[...$('fields5').querySelectorAll('input')];
 // Mirror WorldHud's full footprint so uncollapsing at an edge won't move the card.
 function cardSize(){
  const text=(fields&2?24:0)+(fields&4?20:0)+(fields&24?18:0);
  const body=Math.max(fields&1?68:0,text);
  return {w:(fields&1)&&!text&&!(fields&64)?88:302,h:body+20+(fields&64?22:0),text,body}
 }
 let painted=0;
 function preview({w,h,text,body}){
  if(painted===fields)return;
  painted=fields;
  const start=fields&1?86:12,end=w-12,space=end-start;
  let top=12+(body-text)/2;
  const rect=(x,y,a,b,color)=>'<rect x="'+x+'" y="'+y+'" width="'+a+'" height="'+b+'" rx="3" fill="'+color+'"/>';
  let art='<defs><linearGradient id="sky5" x2="0.8" y2="1"><stop stop-color="#ffe09b"/><stop offset=".55" stop-color="#da737e"/><stop offset="1" stop-color="#675db3"/></linearGradient></defs>';
  if(fields&1)art+=rect(text?10:(w-64)/2,9,64,64,'url(#sky5)');
  if(fields&2){art+=rect(start,top,space,10,'#fff9e9');top+=24}
  if(fields&4){art+=rect(start,top,space*.62,7,'#a3b8cc');top+=20}
  if(fields&8)art+=rect(start,top,space*.44,6,'#ffdb99');
  if(fields&16)art+=rect(fields&8?end-space*.37:start,top,space*.37,6,'#95e7dc');
  if(fields&64)art+=rect(12,h-30,42,7,'#ffdb99')+rect(61,h-30,w-82,7,'#cce0f5');
  if(fields&32)art+=rect(10,h-10,w-20,5,'#95e7dc');
  marker.innerHTML='<svg aria-hidden="true" viewBox="0 0 '+w+' '+h+'">'+art+'</svg>'
 }
 // WorldHud uses the smaller of the two 1920×1080 scale factors, including on ultrawide displays.
 function limits(){
  const {w,h}=cardSize();
  const maxX=Math.min(9999,Math.floor(width-w*scale/100)),maxY=Math.min(9999,Math.floor(height-h*scale/100));
  $('hx').max=maxX;$('hy').max=maxY;
  return [clamp(x,maxX),clamp(y,maxY)]
 }
 function reflect(){
  $('enabled5').checked=!!on;$('details5').checked=!!details;
  for(const choice of choices){
   choice.checked=!!(fields&+choice.value);
   choice.disabled=fields===+choice.value
  }
  put('fieldTip5',!(fields&(fields-1))?'至少保留一项':fields&64?
   (client7.active?'根据网易云客户端队列预测':'下一首确定后显示，收起时保留'):'');
  scale=clamp(scale,175,60);lyricSize=clamp(lyricSize,160,60);lyricOpacity=clamp(lyricOpacity,100);
  const [px,py]=limits();
  for(const [id,v] of [['hx',px],['hy',py],['hs',scale],['ls',lyricSize],['lo',lyricOpacity]]){
   $(id).value=v;put(id+'v',v+(id==='hx'||id==='hy'?'':'%'))
  }
  stage.style.aspectRatio=width+'/'+height;
  stage.style.width='min(100%,'+Math.round(Math.max(124,Math.min(innerHeight*.38,innerHeight-(innerHeight>630?405:350)))*width/height)+'px)';
  const card=cardSize();preview(card);
  Object.assign(marker.style,{left:px*100/width+'%',top:py*100/height+'%',width:card.w*scale/width+'%',height:card.h*scale/height+'%'});
  Object.assign($('previewLyrics5').style,{fontSize:18*lyricSize/100+'px',opacity:lyricOpacity/100});
  $('words7').style.setProperty('--lyric-size',lyricSize/100);
  $('words7').style.opacity=lyricOpacity/100;
  $('lyricNow').style.opacity=lyricOpacity/100;
  $('lyricNow').style.zoom=lyricSize/100;
  redraw22()
 }
 let last='',saved,stamp5=0;
 function publish(force=false){
  const now=performance.now(),d=client7.current,hint=client7.hint;
  let t=queue[index],at=0,len=0,state=0;
  const kind=source10(t);
  const source=d?'云音乐客户端'+(d.timing==='estimated'?' ≈':''):kind==='qq'?'QQ 音乐 · 内置':kind==='bi'?'哔哩哔哩 · 内置':'网易云 · 内置';
  if(client7.active){
   t=null;
   if(on&&d){
    state=d.playing?1:2;at=d.at;len=d.len;
    t=[d.id,hint||d.title,d.artist,'',false,d.cover]
   }
  }else if(on&&t){
   if(local&&!engine.ended){
    state=engine.paused?2:engine.seeking||engine.readyState<3?3:1;
    at=engine.currentTime;len=engine.duration
   }else if(webTrack&&webSeen){
    state=$('play').textContent==='▶'?2:webRunning36&&now-webStamp36<1400?1:3;
    at=webTime;len=webLen
   }
  }
  if(on&&!menu.hidden&&!document.hidden){state=4;if(!t)t=['','曲目预览','调整位置与缩放']}
  const planned=state&&(fields&64)?(client7.active?[null,d?.nextTitle,d?.nextArtist]:hudNext5()):null;
  const next=planned?.[1]?[planned[1],fields&4?planned[2]:''].filter(Boolean).join(' · ').slice(0,200):'';
  const art=state&&(fields&1)?(d?d.cover||'':t?.[5]||(kind==='ne'&&covers38.get(t?.[0]))||''):'';
  const key=[stream,state,source,x,y,scale,details,lyricSize,lyricOpacity,fields,planned?.[0],next,art,d?.id,hint].join('|');
  if(!force&&key===last&&(!state||now-stamp5<430))return;
  stamp5=now;last=key;
  raw('hud5:'+JSON.stringify({seq:stream,state,source,x,y,scale,details,lyricSize,lyricOpacity,fields,next,predicted:client7.active&&!!next,at:Number.isFinite(at)?at:0,len:Number.isFinite(len)?len:0,
    title:String(t?.[1]||'').slice(0,160),artist:String(t?.[2]||'').slice(0,120),art:String(art).replace(/^(http:)?\/\//i,'https://').slice(0,1200)}))
 }
 function flush(){
  if(!saved)return;
  clearTimeout(saved);saved=0;
  put('hudError5','');put('lyricError5','');
  raw('hudpref5:'+[on,x,y,scale,details,lyricSize,lyricOpacity,fields].join(','))
 }
 function change(){
  reflect();publish(true);clearTimeout(saved);saved=setTimeout(flush,220)
 }
 const toggle=visible=>{
  if(!visible)flush();
  menu.hidden=!visible;$('openHud5').setAttribute('aria-expanded',visible);
  if(visible)raw('hudview5');
  reflect();publish(true)
 };
 $('openHud5').onclick=()=>toggle(menu.hidden);$('closeHud5').onclick=()=>toggle(false);
 $('restore5').onclick=()=>{[,x,y,scale]=defaults;change();flush()};
 $('resetLyrics5').onclick=()=>{lyricSize=lyricOpacity=100;change();flush()};
 menu.oninput=e=>{
  on=+$('enabled5').checked;details=+$('details5').checked;
  if(e.target.closest('#fields5')){
   fields=choices.reduce((mask,c)=>c.checked?mask|+c.value:mask,0)||fields;
   [x,y]=limits()
  }
  if(e.target.type==='range'){x=+$('hx').value;y=+$('hy').value;scale=+$('hs').value;[x,y]=limits()}
  change()
 };
 $('lyricControls5').oninput=()=>{lyricSize=+$('ls').value;lyricOpacity=+$('lo').value;change()};
 menu.onchange=$('lyricControls5').onchange=flush;
 function move(e){
  if(e.pointerId!==drag?.id)return;
  const rect=stage.getBoundingClientRect();
  x=(e.clientX-rect.left)*width/rect.width-drag.x;y=(e.clientY-rect.top)*height/rect.height-drag.y;
  [x,y]=limits();change()
 }
 stage.onpointerdown=e=>{
  if(e.button!==0||drag)return;
  e.preventDefault();marker.focus({preventScroll:true});
  const rect=marker.getBoundingClientRect();
  const dx=e.target===marker?(e.clientX-rect.left)/rect.width:.5,dy=e.target===marker?(e.clientY-rect.top)/rect.height:.5;
  const {w,h}=cardSize();
  drag={id:e.pointerId,x:w*scale/100*dx,y:h*scale/100*dy};
  stage.setPointerCapture(e.pointerId);stage.classList.add('grab5');move(e)
 };
 stage.onpointermove=move;
 stage.onpointerup=stage.onpointercancel=stage.onlostpointercapture=e=>{
  if(drag?.id!==e.pointerId)return;
  if(e.type==='pointerup')move(e);
  drag=null;stage.classList.remove('grab5');flush()
 };
 marker.onkeydown=e=>{
  const d={ArrowLeft:[-1,0],ArrowRight:[1,0],ArrowUp:[0,-1],ArrowDown:[0,1]}[e.key];
  if(!d||e.ctrlKey||e.altKey||e.metaKey)return;
  e.preventDefault();const step=e.shiftKey?10:1;
  x=+$('hx').value+d[0]*step;y=+$('hy').value+d[1]*step;[x,y]=limits();change()
 };
 document.addEventListener('pointerdown',e=>{if(!menu.hidden&&!e.target.closest('#hudMenu5,#openHud5,#adjust7'))toggle(false)});
 document.addEventListener('keydown',e=>{if(!menu.hidden&&e.key==='Escape')toggle(false)});
 window.addEventListener('blur',flush);
 window.addEventListener('resize',()=>{if(!menu.hidden){raw('hudview5');reflect()}});
 document.addEventListener('visibilitychange',()=>{if(document.hidden)flush();else if(!menu.hidden)raw('hudview5');publish(true)});
 const baseJump=jump;
 jump=(v,done)=>{baseJump(v,done);if(done)publish(true)};
 const beforeUpdate=update;
 update=s=>{
  if(s.hudToggle5){on=+!on;change();flush();return}
  if(s.hudView5){
   const [w,h]=s.hudView5,k=Math.min(w/1920,h/1080);
   if(k>0&&Number.isFinite(k)){width=w/k;height=h/k;put('viewSize5',w+' × '+h);reflect()}
   return
  }
  if(s.hudSaveError5){for(const id of ['hudError5','lyricError5'])put(id,'本次已调整，设置未保存');redraw22();return}
  if(s.tick5){if(!menu.hidden)toggle(false);client7.tick();publish();return}
  beforeUpdate(s);
  if(s.desktop7||s.pulse)publish()
 };
 setInterval(()=>{client7.tick();publish()},125);
 client7.publish=()=>publish(true);
 reflect();publish()
})();
