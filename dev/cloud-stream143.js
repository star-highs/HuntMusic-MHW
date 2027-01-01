// Direct media loads in WebView2 can sit at HAVE_NOTHING even after
// several seconds of playable MP3 data have arrived. Feed small verified
// blocks to Chromium's MPEG parser instead. Only the active track uses this.
let preferStandardUntil143=0;
function canStream143(){
 return typeof MediaSource!=='undefined'&&typeof fetch==='function'&&
    !!window.chrome?.webview?.postMessage&&MediaSource.isTypeSupported?.('audio/mpeg')
}
function buffered143(a,at=a.currentTime){
 const b=a.buffered;
 if(b)for(let i=0;i<b.length;i++)if(b.start(i)<=at+.08&&b.end(i)>at)return b.end(i)-at;
 return 0
}
function note143(a,event,why,status=0){
 const w=watch13;if(!w||w.source!=='ne'||!canStream143())return;
 w.notes143??=new Set();
 if(w.notes143.has(event)||w.notes143.size>=6)return;
 w.notes143.add(event);
 const ms=n=>Math.min(999999999,Math.max(0,Math.round(n)||0));
 raw('cloudNote143:'+[event,why,+a.dataset.kbps142||0,ms(a.currentTime*1000),
  ms(buffered143(a)*1000),ms(performance.now()-(w.begin143??w.last)),status].join(' '))
}
function quietQueue143(t){
 const w=watch13;
 if((w?.source!=='ne'&&source10(t)!=='ne')||!canStream143())return false;
 if(w?.source==='ne'){
  if(!local||w.hold||engine.seeking||engine.readyState<3||engine.dataset.standard||
      buffered143(engine)<22){
   w.deferred142=true;return true
  }
  if(queue[planned32()]?.[0]!==t[0])return true
 }
 return source10(t)==='ne'&&!w
}
function closeStream143(a){
 const p=a.pipe143;if(!p)return;
 delete a.pipe143;p.close()
}
function playSource143(a,id,standard,fallback){
 closeStream143(a);
 const base=sourceUrl142(a,id,standard);
 if(watch13)watch13.data143=undefined;
 if(!/^\d+$/.test(id)||!canStream143()||a.dataset.direct143){
  a.src=base;return
 }
 let ms,url;
 try{ms=new MediaSource();url=URL.createObjectURL(ms)}catch{a.src=base;return}
 const token=a.dataset.load142;
 let sb=null,busy=false,done=false,controller=null,revision=0;
 let offset=0,total=0,rate=0,duration=0,origin=0,reset=null,tries=0,slowReads=0;
 let targetSize=24576,held=null,parkedFailure=null,starved=0;
 const begun=performance.now();
 const current=()=>a.pipe143===pipe&&local&&a===engine&&a.dataset.load142===token;
 const stopped=()=>watch13?.hold||window.client7?.suspended;
 function cancel(){
  revision++;
  if(controller){controller.abort();controller=null;raw('cloudStop143:'+token)}
 }
 function close(){
  cancel();
  ms.removeEventListener('sourceopen',start);
  a.removeEventListener('timeupdate',pump);
  a.removeEventListener('play',resume);
  a.removeEventListener('waiting',waiting);
  a.removeEventListener('seeking',seek);
  if(sb){sb.onupdateend=sb.onerror=null}
  URL.revokeObjectURL(url)
 }
 function fail(why,status=0){
  if(!current())return;
  if(stopped()){parkedFailure=[why,status];return}
  fallback(why,status)
 }
 function waiting(){
  if(!current()||stopped()||a.seeking||a.currentTime<.25)return;
  if(warm.size){discardNext();watch13.deferred142=true}
  if(++starved===2){
   note143(a,'slow','wait');
   if(!standard&&rate>128&&slowReads>0){
    preferStandardUntil143=performance.now()+120000;
    fail('rate')
   }
  }
 }
 function resume(){
  if(parkedFailure){const f=parkedFailure;parkedFailure=null;fail(...f)}
  else pump()
 }
 function seek(){
  if(!current()||!sb||!duration||!total||buffered143(a)>.01||
     a.currentTime>=duration-.1)return;
  cancel();held=null;tries=slowReads=0;
  // CBR MP3. Start before the target so that the decoder has a frame
  // boundary and bit reservoir before the requested time.
  reset=Math.max(0,a.currentTime-1.25);
  try{
   // Reset even between appends. The last block can end inside a frame,
   // in which case changing timestampOffset without abort() throws.
   if(done){sb.timestampOffset=0;done=false}
   if(ms.readyState==='open')sb.abort()
  }catch{if(!sb.updating){fail('decode');return}}
  pump()
 }
 function start(){
  if(!current()||sb)return;
  try{
   sb=ms.addSourceBuffer('audio/mpeg');
   sb.onupdateend=pump;
   sb.onerror=()=>fail('decode');
   pump()
  }catch{fail('decode')}
 }
 function append(data){
  if(!current()||ms.readyState!=='open')return;
  sb.appendBuffer(data)
 }
 async function pump(){
  if(!current()||done||busy||!sb||sb.updating||stopped()||ms.readyState!=='open')return;
  if(reset!==null){
   try{
    if(sb.buffered.length){sb.remove(0,Math.max(duration,sb.buffered.end(sb.buffered.length-1))+.1);return}
    offset=Math.min(total-1,origin+Math.floor(reset*rate*125));
    sb.timestampOffset=offset?Math.max(0,(offset-origin)/(rate*125)):0;
    reset=null;targetSize=24576
   }catch{fail('decode');return}
  }
  if(total&&offset>=total){
   try{ms.endOfStream();done=true;resumePrime142()}catch{fail('decode')}
   return
  }
  const ahead=buffered143(a);
  if(ahead>=22&&!standard)resumePrime142();
  if(ahead>=30)return;
  if(a.currentTime>55&&sb.buffered.length&&sb.buffered.start(0)<a.currentTime-52){
   try{sb.remove(0,a.currentTime-25);return}catch{}
  }
  const part=offset,n=targetSize,rev=revision;
  const started=performance.now();
  busy=true;
  const abort=controller=new AbortController();
  try{
   const r=await fetch(base+'&part='+part+'&n='+n,{credentials:'omit',mode:'cors',
                   cache:'no-store',redirect:'error',signal:abort.signal});
   if(!current()||rev!==revision)return;
   if(!r.ok){
    if(r.status===404){fail('api',404);return}
    if(r.status===502){fail('range',502);return}
    throw Object.assign(Error('network'),{status:r.status})
   }
   const bytes=+r.headers.get('X-HM-Total'),kb=+r.headers.get('X-HM-Rate');
   const chunk=new Uint8Array(await r.arrayBuffer());
   if(!current()||rev!==revision)return;
   if(!Number.isSafeInteger(bytes)||bytes<=part||chunk.length!==Math.min(n,bytes-part)||
       ![128,192,256,320].includes(kb)||total&&(bytes!==total||kb!==rate)){
    fail('range');return
   }
   const received=performance.now(),elapsed=received-started,seconds=chunk.length/(kb*125);
   watch13.data143=received;
   tries=0;
   if(!total){
    total=bytes;rate=kb;
    const t=+r.headers.get('X-HM-Time')/1000;
    duration=t>0&&t<=86400?t:total/(rate*125);
    // Skip the ID3v2 header when estimating a byte position for a seek.
    if(chunk.length>10&&chunk[0]===73&&chunk[1]===68&&chunk[2]===51&&
       chunk[3]>=2&&chunk[3]<=4&&!chunk.subarray(6,10).some(n=>n>127)){
     const footer=chunk[3]===4&&(chunk[5]&16)?10:0;
     const tag=10+footer+chunk.subarray(6,10).reduce((n,v)=>n*128+v,0);
     if(tag<total&&tag<=8*1024*1024)origin=tag
    }
    ms.duration=duration;
    route142({route142:id,load142:token,kbps142:rate})
   }
   offset+=chunk.length;
   if(!part&&origin>=offset){
    // No sound in a leading picture/tag block. The data endpoint already
    // verified the total file size, so go directly to the first audio byte.
    offset=origin;return
   }
   const slow=elapsed>seconds*1030;
   if(!standard&&kb>128){
    slowReads=slow?slowReads+1:0;
    const verySlow=slow&&elapsed>1800&&elapsed>seconds*2700;
    if((slowReads>=2||verySlow)&&buffered143(a)<2.5){
     // A single expensive connection setup should not lower the next song.
     if(slowReads>=2)preferStandardUntil143=performance.now()+120000;
     fail('rate');return
    }
   }
   // A second block distinguishes initial latency from sustained low
   // throughput. If even 128 kbps runs short, accumulate a small reserve
   // before starting or resuming instead of playing in one-second bursts.
   const initial=!part||part===origin;
   const starving=rate===128&&!a.seeking&&a.currentTime>0&&a.readyState<3;
   if(!held&&slow&&(initial||starving)&&offset<total){
    held={chunks:[chunk],since:received,goal:2};
    return
   }
   if(held){
    held.chunks.push(chunk);
    if(rate===128&&slow&&held.chunks.length===2){
     held.goal=4;
     notice('网易云 · 当前连接较慢，正在多缓冲几秒…');
     note143(a,'slow','rate')
    }
    if(held.chunks.length<held.goal&&offset<total&&received-held.since<6000&&
       (a.currentTime>0||received-begun<9500))return;
    const joined=new Uint8Array(held.chunks.reduce((size,b)=>size+b.length,0));
    let cursor=0;for(const b of held.chunks){joined.set(b,cursor);cursor+=b.length}
    held=null;append(joined)
   }else append(chunk);
   // Grow only when the next read is predicted to finish before the
   // existing buffer drains. Limit the expected request to four seconds.
   const budget=Math.min(4,Math.max(.4,buffered143(a)*.58));
   const predicted=budget*1000*chunk.length/Math.max(1,elapsed);
   targetSize=slow?24576:Math.min(262144,Math.max(24576,Math.min(n*2,Math.floor(predicted/8192)*8192)))
  }catch(e){
   if(!current()||rev!==revision)return;
   if(e instanceof TypeError||e.status){
    if(tries++<1&&buffered143(a)>2){targetSize=24576;return}
    fail(e.status===504?'timeout':'network',e.status||0)
   }else fail('decode')
  }finally{
   if(controller===abort)controller=null;
   busy=false;
   if(current()&&!sb.updating&&!parkedFailure)pump()
  }
 }
 const pipe=a.pipe143={close};
 ms.addEventListener('sourceopen',start);
 a.addEventListener('timeupdate',pump);
 a.addEventListener('play',resume);
 a.addEventListener('waiting',waiting);
 a.addEventListener('seeking',seek);
 a.src=url
}
