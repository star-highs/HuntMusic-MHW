// The game reports its own slider drawing only after rendering that snapshot.
// 0 = closed, 1 = local or JPEG-only, 2 = native seek and volume rails.
let panel141=1,frame141=0;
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
