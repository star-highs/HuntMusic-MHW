// The game reports its own slider drawing only after rendering that snapshot.
// 0 = closed, 1 = local or JPEG-only, 2 = native seek and volume rails.
let panel141=1,frame141=0;
const measure141='INIT_PERF141'==='true';
if(measure141||'INIT_LIGHT142'==='true')document.addEventListener('click',event=>{
 if(event.target.closest?.('#liveOpen')&&$('liveMenu')?.hidden)raw('request141')
},true);
function mirror141(packet){
 const value=packet?.mirror141;
 if(value!==0&&value!==1&&value!==2)return false;
 if(panel141===packet.mirror141)return true;
 const wasClosed=!panel141;
 panel141=value;
 if(wasClosed!==!panel141)document.documentElement.classList.toggle("closed141",!panel141&&(local||webTrack));
 if(!panel141){
  if(frame141)cancelAnimationFrame(frame141);
  frame141=0;motion36=nextMotion10=trailing10=0;
 }else{
  sent36=-Infinity;
  // The host always captures the first frame on reopen. Keep pending
  // changes and the last label so only real differences request a tail.
  if(wasClosed)nextFrame36=0;
  else if(panel141===1){
   if(local||webTrack)dirty36=true;
   nextFrame36=0;shown36=-1
  }
  if(!frame141)frame141=requestAnimationFrame(frame36)
 }
 return true
}
// Only opted-in diagnostics request this short clock probe. The JS timer is
// independent of the visible menu. It is not evidence of an audible output.
function clock141(token){
 const until=performance.now()+12000;
 function sample(){
  if(!watch13||watch13.token!==token||watch13.hold||stream!==token)return;
  if(local?!engine.paused&&engine.currentTime>.04:webTrack&&webSeen&&webRunning36&&webTime>.04){
   raw('clock141:'+token);return
  }
  if(performance.now()<until)setTimeout(sample,20)
 }
 setTimeout(sample,20)
}
