// One attempt owns all load, clock and end signals. A retry or an automatic
// skip inherits the failed songs. A manual choice starts a fresh round.
let watch13=null,round13=null;
function continue13(missed,action){
 const prior=round13;round13=missed;
 try{action()}finally{round13=prior}
}
function start13(token,source){
 watch13={token,source,missed:round13||new Set(),hold:false,started:false,played:0,nextPoll:0};
 resetClock13(0)
}
function resetClock13(at=null){
 const w=watch13;if(!w)return;
 w.last=performance.now();w.tail=null;w.at=at
}
function hold13(on){
 if(watch13&&watch13.hold!==on){watch13.hold=on;resetClock13()}
}
function progress13(at,len,playing,stalled,now=performance.now()){
 const w=watch13;if(!w||w.hold||w.token!==stream||!Number.isFinite(at))return;
 if(w.at===null||Math.abs(at-w.at)>.04){
  if(playing&&!stalled&&at>0){
   w.started=true;
   if(w.at>0&&at>w.at){
    w.played+=at-w.at;
    if(w.played>2&&w.missed.size)w.missed.clear()
   }
  }
  w.at=at;w.last=now;w.tail=null
 }
 if(w.started&&!playing&&!stalled&&len>1&&at>=len-.75)w.tail??=now;
 else w.tail=null
}
function finish13(token){
 if(!watch13||watch13.hold||watch13.token!==token||token!==stream)return;
 watch13=null;completed()
}
function stop13(reason){
 phase23='';webRunning36=false;
 if(webTrack)raw('pauseweb');
 stopLocal();discardNext();
 put('queueInfo',reason);put('play','▶');notice(reason);redraw22()
}
// Priority insertions reorder the queue. A video row can also become an
// episode and then revert when leaving. Use a stable key instead of an index.
function key13(t){
 const id=String(t[0]),src=source10(t);
 return src+':'+(src==='bi'&&t[7]!==-1?id.replace(/^(BV[A-Za-z0-9]{10})p\d+$/,'$1'):id)
}
function next13(missed){
 const eligible=i=>idOK(queue[i])&&!missed.has(key13(queue[i]));
 priority38=priority38.filter(eligible);
 if(priority38.length)return advance32(1);
 if(order!=='shuffle'){
  for(let n=1;n<queue.length;n++){
   const i=(index+n)%queue.length;
   if(eligible(i))return i
  }
  return -1
 }
 // Filter both the remaining round and, if necessary, a single refill.
 // Repeatedly calling advance32 here would create fake listening history.
 for(let pass=0;pass<2;pass++){
  if(planned32()<0||!random32)return -1;
  const s=random32;
  s.left=s.left.filter(eligible);s.ahead=s.ahead.filter(eligible);
  if(s.left.length||s.ahead.length)return advance32(1)
 }
 return -1
}
function failed13(token,reason,login=false){
 const w=watch13;
 if(!w||w.token!==token||stream!==token||w.hold||window.client7?.active)return;
 const room=window.coopTest?.together;
 if(login||order==='one'||room?.on&&room.state&&!room.leading()&&room.alive(room.state.o)){
  stop13(reason);return
 }
 w.missed.add(key13(queue[index]));
 if(webTrack){raw('pauseweb');webTrack=false}
 if(local)delete engine.dataset.id; // Don't return a stalled element to the warm cache.
 watch13=null;webRunning36=false;
 continue13(w.missed,()=>liveTest.recover(()=>{
  const n=next13(w.missed);
  if(n<0){stop13('本轮可选歌曲都未能播放，请检查网络或账号后重试');return}
  playAt(n);notice(reason+' · 已跳到下一首')
 }))
}
function tick13(now=performance.now()){
 const w=watch13;
 if(!w||w.token!==stream||w.hold||window.client7?.suspended||dragging==='seek')return;
 if(local){
  if(engine.ended){finish13(w.token);return}
  progress13(engine.currentTime,engine.duration,!engine.paused,engine.seeking||engine.readyState<3,now)
 }
 if(w.tail!==null&&now-w.tail>=1500){finish13(w.token);return}
 if(now-w.last<(!w.started&&w.source==='qq'?32000:16000))return;
 if(local&&!w.started&&w.fallback){w.fallback();return}
 failed13(w.token,w.started?'歌曲长时间无进度':'歌曲加载超时')
}
// Share the HUD schedule. The host continues sending tick5 while a hidden
// WebView may throttle JavaScript intervals. Both paths share this deadline.
function poll13(){
 const w=watch13;if(!w||w.hold)return;
 const now=performance.now();if(now<w.nextPoll)return;
 w.nextPoll=now+1000;tick13(now)
}
