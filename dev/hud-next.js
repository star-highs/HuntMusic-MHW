// Read only the plan already chosen by the player. planned32() can refill
// a shuffle bag, and Bilibili's upNext() can draw a random episode.
function hudNext5(){
 const current=queue[index];
 if(window.client7?.active||!current||order==='one')return null;
 const valid=t=>idOK(t)&&t[0]!==current[0]?t:null;
 const room=window.coopTest?.together;
 if(room?.on&&room.state&&!room.leading()&&room.alive(room.state.o)){
  const s=room.state;
  // Guests wait for the host at the end of a track. Their local mode
  // can still say "order" while the host is looping a single song.
  if(window.coopTest.mismatch||s.od==='one'||s.song?.[0]!==current[0])return null;
  return valid(s.up?.[0]);
 }
 let i=priority38[0];
 if(i==null){
  if(order==='shuffle'){
   const s=random32;
   if(!s)return null;
   i=s.ahead.length?s.ahead[s.ahead.length-1]:s.left[s.left.length-1];
  }else i=nextIndex(index,1);
 }
 let t=queue[i];
 if(window.hudEpisode5)t=window.hudEpisode5(t);
 else if(window.biliAhead)t=window.biliAhead()[0]||t;
 return valid(t);
}
