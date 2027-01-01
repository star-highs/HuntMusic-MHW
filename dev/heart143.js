let heartNoticeTimer143,verifyNext143=false;
function hideHeart143(){
 clearTimeout(heartNoticeTimer143);$('heartNotice143').hidden=true;redraw22()
}
function heartNotice143(text){
 clearTimeout(heartNoticeTimer143);
 const box=$('heartNotice143');box.textContent=text;box.hidden=false;redraw22();
 heartNoticeTimer143=setTimeout(hideHeart143,4500)
}
// A hollow heart is an explicit add, even during the initial read. An
// unknown state must never turn a click into a deletion once it arrives.
function ask38(track=''){
 if(QQ||BILI||window.client7?.active)return;
 if(!owner38||String(account)!==owner38){
  if(track)heartNotice143('请先确认网易云登录状态');
  return
 }
 if(track&&!/^\d{1,15}$/.test(track))return;
 const op=!track?'':liked38?.has(track)?'del':'add';
 if(pending38){
  if(track&&!pending38.track&&!pending38.intent){
   pending38.intent={track,op};heartNotice143('正在确认红心状态…');hearts38()
  }
  return
 }
 // If an earlier write could have committed, refresh before another click
 // may submit it again. Preserve the direction the user actually chose.
 const refresh=verifyNext143?.owner===owner38?verifyNext143:null;
 const intent=track&&(!liked38||refresh)?{track,op,refresh}:null;
 const r=pending38=intent?{track:'',op:'',intent}:{track,op};
 timer38=setTimeout(()=>{if(pending38===r)failed38('timeout')},16000);
 if(track)heartNotice143(intent?'正在确认红心状态…':op==='add'?'正在添加红心…':'正在取消红心…');
 hearts38();
 raw(r.track?'like38:'+owner38+':'+track+':'+op:'likes38:'+owner38)
}
function failed38(why,background=false,pid=''){
 const r=pending38;if(!r)return;
 pending38=null;clearTimeout(timer38);
 if(why==='login')liked38=null;
 if(r.track&&['unconfirmed','verify400','verifyLimit','timeout','network','incomplete'].includes(why))
  verifyNext143={owner:owner38,pid:/^[1-9]\d{0,15}$/.test(pid)?String(pid):''};
 if(!background&&!QQ&&!BILI&&!window.client7?.active&&(r.track||r.intent)){
  const msg={
   login:'请确认网易云账号后重试',list:'未找到此账号的「我喜欢的音乐」',
   limit:'网易云请求频繁，请稍后重试',network:'红心同步失败，请检查网络后重试',
   timeout:'红心同步超时，请稍后重试',bridge:'网易云页面暂未就绪，请稍后重试',
   rejected:'网易云未接受此次红心操作，请稍后重试',incomplete:'红心列表未读完整，请稍后重试',
   lookup400:'读取红心歌单失败（400），尚未提交更改',
   rejected400:'网易云未接受'+(r.op==='del'?'取消':'添加')+'红心请求（400），请稍后重试',
   verify400:'红心更改已提交，复查失败（400）。请刷新「我喜欢的音乐」',
   verifyLimit:'红心更改已提交，网易云暂时限制查询。请稍后刷新「我喜欢的音乐」',
   unconfirmed:'红心更改尚未确认，请先刷新「我喜欢的音乐」'
  };
  heartNotice143(msg[why]||'红心未确认，请刷新后重试')
 }
 hearts38()
}
function receive38(r){
 const req=pending38;
 if(!req||r.owner!==owner38||String(r.track||'')!==req.track||(r.op||'')!==req.op)return;
 if(!r.ok||!Array.isArray(r.ids)){failed38(r.why,r.background10,r.pid);return}
 const next=new Set(r.ids.map(String));
 if(r.track&&next.has(req.track)!==(req.op==='add')){failed38('unconfirmed',r.background10,r.pid);return}
 verifyNext143=false;liked38=next;pending38=null;clearTimeout(timer38);hearts38();
 if(r.background10||QQ||BILI||window.client7?.active||String(account)!==owner38)return;
 if(req.intent){
  const {track,op}=req.intent;
  if(next.has(track)!==(op==='add'))ask38(track);
  else{
   heartNotice143(op==='add'?'这首歌已添加红心':'这首歌已取消红心');
   if(req.intent.refresh){
    cache.delete('mine');
    const pid=req.intent.refresh.pid;
    if(pid)cache.delete('list:'+pid);
    if(pid&&route==='list:'+pid)navigate(route,false)
   }
  }
  return
 }
 if(r.track){
  heartNotice143(r.op==='add'?'已添加红心':'已取消红心');
  cache.delete('mine');cache.delete('list:'+r.pid);
  if(route==='list:'+r.pid)navigate(route,false)
 }
}
function heartButton38(b,t){
 if(!b)return;
 b.className='heart38';
 b.hidden=QQ||BILI||!t||source10(t)!=='ne'||!/^\d{1,15}$/.test(t[0]);
 if(b.hidden)return;
 const id=String(t[0]),on=liked38?.has(id);
 const target=pending38?.track||pending38?.intent?.track;
 b.classList.toggle('liked38',!!on);
 b.textContent=target===id?'…':on?'♥':'♡';
 b.disabled=!!target;
 b.title=!owner38?'请确认网易云登录状态':target?'正在同步红心':
  !liked38?'确认并添加红心':on?'取消红心':'添加红心';
 b.setAttribute('aria-label',b.title);
 b.setAttribute('aria-pressed',liked38?String(on):'mixed');
 b.onclick=e=>{e.stopPropagation();ask38(id)}
}
