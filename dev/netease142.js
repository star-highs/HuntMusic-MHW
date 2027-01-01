// The media address lives in the host. Only the local request number, track
// and quality cross this bridge. A preloaded Audio keeps its number on use.
let request142=Date.now();
function sourceUrl142(a,id){
 const base='https://audio.huntmusic.invalid/'+id;
 if(!/^\d+$/.test(id))return base;
 a.dataset.load142=String(++request142);
 return base+'?hm142='+a.dataset.load142
}
function route142(s){
 const a=engine.dataset.id===s.route142?engine:warm.get(s.route142);
 if(!a||!s.load142||a.dataset.load142!==s.load142||a.dataset.standard)return;
 if(s.kbps142===0)a.dataset.standard='1';
 else{
  a.dataset.kbps142=String(s.kbps142);
  if(s.kbps142===320)a.dataset.high='1'
 }
 // A range request for the same resource must not refresh the deadline.
 if(local&&a===engine&&watch13?.source==='ne'&&watch13.route142===undefined){
  watch13.route142=performance.now();
  if(!watch13.hold&&a.readyState<3)notice(buffering142(a))
 }
}
function deferPrime142(){
 const w=watch13;
 if(w?.source!=='ne'||w.hold)return false;
 if(local?(engine.readyState>=3&&!engine.seeking):(!webTrack||webSeen))return false;
 w.deferred142=true;return true
}
function resumePrime142(){
 if(!watch13?.deferred142)return;
 watch13.deferred142=false;prepareNext()
}
function buffering142(a){
 if(a.dataset.standard)return '网易云 · 标准链接正在缓冲…';
 if(a.dataset.kbps142)return '网易云 · '+a.dataset.kbps142+' kbps 正在缓冲…';
 return '正在缓冲…'
}
function recover142(w,now){
 if(!local||w.source!=='ne'||!w.fallback)return false;
 // A decoder may still report ready while its clock is frozen. Give it the
 // full 16 seconds. Confirmed buffering can move on at eight seconds once
 // the account request has selected a route. Errors are immediate.
 const selected=w.started||engine.dataset.standard||engine.dataset.kbps142;
 const buffering=engine.readyState<3||engine.seeking;
 if(!engine.error&&now-w.last<16000&&
    !(selected&&buffering&&now-Math.max(w.last,w.route142??0)>=8000))return false;
 w.fallback();return true
}
function rememberPosition142(a,w){
 if(w.source!=='ne'||seekLater!==null)return;
 const at=a.currentTime>0?a.currentTime:w.at;
 if(Number.isFinite(at)&&at>.04)w.resume142=at
}
function restore142(w,len,at,seek){
 if(!(w.resume142>0)||!Number.isFinite(len)||len<=0||w.hold||dragging==='seek')return false;
 const target=w.resume142;w.resume142=0;
 if(target>=len||Math.abs(target-at)<.3)return false;
 // This is a local recovery, never a user seek. Calling jump() here would
 // broadcast a follower's old position to the rest of the room.
 seek(target);lastSeek=Date.now();resetClock13(target);
 clock11(w.token,target,false);return true
}
