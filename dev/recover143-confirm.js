// Read only the output owned by this attempt. Calling pulse() here would
// consume notifications intended for the library and the like button.
if(key==='song'||key==='checksong'){
 const token=cmd.split(':')[2];
 if(token){
  if(!out?.active||out.seq!==+token)return 'stale';
  if(login&&!user)return 'login';
  if(!p)return 'loading'
 }
}
if(key==='confirm143'){
 const seq=+cmd.split(':')[2];
 if(!out||out.seq!==seq)return 'stale';
 if(out.played&&out.finished)return true;
 if(!out.managed)return 'stale';
 if(login&&!user&&!out.played)return 'login';
 const a=out.node,shown=$('.words .name',p)?.href?.match(/[?&]id=(\d+)/)?.[1];
 if(!out.played||!a||shown&&shown!==id)return 'wait';
 // The user can pause immediately after the initial playing event. An
 // ordinary pause or a short track ending must not trip recovery.
 if(a.paused||a.ended)return true;
 if(a.readyState<3||a.seeking||!Number.isFinite(a.currentTime))return 'wait';
 const before=out.start143;
 out.start143={node:a,at:a.currentTime};
 return before?.node===a&&a.currentTime>before.at+.01?true:'wait'
}
