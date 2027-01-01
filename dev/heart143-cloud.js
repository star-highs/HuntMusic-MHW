const cloud38=window.__hmHearts38||(window.__hmHearts38={});
if(cloud38.owner!==uid){
 cloud38.cancel?.abort();
 Object.assign(cloud38,{owner:uid,cancel:null,packet:null,busy:false})
}
function take38(){const r=cloud38.packet;cloud38.packet=null;return r}
if(key==='likes38'||key==='like38'){
 const [,owner,track='',op='']=cmd.split(':'),write=key==='like38';
 if(!user||uid!==owner||!/^\d{1,16}$/.test(owner)||cloud38.busy||
    write&&(!/^\d{1,15}$/.test(track)||!['add','del'].includes(op)))return false;
 const ctl=new AbortController(),same=()=>cloud38.cancel===ctl&&cloud38.owner===owner;
 cloud38.cancel=ctl;cloud38.busy=true;cloud38.packet=null;
 const timeout=setTimeout(()=>ctl.abort(),12500);
 const fail=why=>{throw Error(why)};
 const check=()=>{
  if(ctl.signal.aborted)fail('timeout');
  if(!same()||!$('.m-tophead .head img')||
     $('.m-tophead a[href*="/user/home?id="]')?.href.match(/id=(\d+)/)?.[1]!==owner)fail('login')
 };
 let phase='lookup',pid;
 const status=code=>{
  if([301,401].includes(code))fail('login');
  if([429,405].includes(code))fail('limit');
  if(code===400)fail(phase==='submit'?'rejected400':phase==='verify'?'verify400':'lookup400');
  fail(code>=500?'network':'rejected')
 };
 const call=async(path,body)=>{
  check();
  const response=await fetch('/api/'+path,{credentials:'same-origin',mode:'same-origin',cache:'no-store',
    redirect:'error',signal:ctl.signal,...(body?{method:'POST',body}:{})});
  if(!response.ok)status(response.status);
  const data=await response.json();check();
  if(Number(data?.code)!==200)status(Number(data?.code));
  return data
 };
 // Use the same request client as the signed-in web page. A read of
 // the owner's playlists validates this particular client before any
 // write. Its minified method name can change with the website build.
 let page,sendPage;
 const usePage=()=>typeof sendPage==='function';
 const pageCall=(path,params)=>new Promise((resolve,reject)=>{
  check();
  let finished=false;
  const finish=(error,value)=>{
   if(finished)return;
   finished=true;clearTimeout(timer);ctl.signal.removeEventListener('abort',abort);
   if(error)reject(error);else resolve(value)
  };
  const abort=()=>finish(Error('timeout'));
  const timer=setTimeout(abort,4900);
  ctl.signal.addEventListener('abort',abort,{once:true});
  const reply=(data,bad=false)=>{
   if(finished)return;
   try{
    check();
    const code=Number(data?.code);
    if(code!==200||bad)status(code||Number(data?.status)||503);
    finish(null,data)
   }catch(e){finish(e)}
  };
  try{
   sendPage.call(page,'/api/'+path,{method:'post',type:'json',cookie:true,
    data:params.toString(),timeout:4500,onload:r=>reply(r),onerror:r=>reply(r,true)})
  }catch{finish(Error('network'))}
 });
 const owned=l=>l&&String(l.userId??l.creator?.userId)===owner&&
    (l.creator?.userId==null||String(l.creator.userId)===owner);
 const playlist=async()=>{
  const data=usePage()?
   await pageCall('user/playlist',new URLSearchParams({uid:owner,limit:'100',offset:'0'})):
   await call('user/playlist?uid='+owner+'&limit=100&offset=0');
  const item=data.playlist?.find(x=>owned(x)&&Number(x.specialType)===5);
  if(!item||!/^[1-9]\d{0,15}$/.test(String(item.id)))fail('list');
  return String(item.id)
 };
 const idsFrom=rows=>{
  if(!Array.isArray(rows))fail('incomplete');
  const ids=rows.map(x=>String(x?.id??x));
  if(ids.some(x=>!/^\d{1,15}$/.test(x)))fail('incomplete');
  return ids
 };
 const detail=async pid=>{
  const list=(await call('v6/playlist/detail?id='+pid+'&n=0&s=0')).playlist;
  if(!owned(list)||String(list.id)!==pid||list.specialType!=null&&Number(list.specialType)!==5)fail('list');
  const ids=idsFrom(list.trackIds);
  if(!Number.isInteger(list.trackCount)||ids.length!==list.trackCount)fail('incomplete');
  return ids
 };
 const matches=ids=>ids.includes(track)===(op==='add');
 const snapshot=async pid=>{
  try{
   const data=await call('song/like/get?uid='+owner);
   if(data.userId&&String(data.userId)!==owner)fail('login');
   const ids=idsFrom(data.ids);
   if(!write||matches(ids))return ids
  }catch(e){
   if(ctl.signal.aborted||['limit','login'].includes(e.message))throw e
  }
  return detail(pid||await playlist())
 };
 (async()=>{
  let rejection;
  if(write){
   // During login the document may be present before its request library.
   // Do not downgrade a write to the legacy form once it has been sent.
   if(window.nej&&!window.nej.j?.bc0a){
    await new Promise(resolve=>setTimeout(resolve,350));check()
   }
   page=window.nej?.j;sendPage=page?.bc0a;
   pid=await playlist();check();
   // One user action issues at most one write. An ambiguous acknowledgement
   // is resolved only with reads, never by replaying the operation.
   const body=new URLSearchParams({pid,op,trackIds:'['+track+']'});
   phase='submit';
   try{
    if(usePage())await pageCall('playlist/manipulate/tracks',body);
    else{
     const token=document.cookie.match(/(?:^|;\s*)__csrf=([^;]+)/)?.[1];
     if(token)body.set('csrf_token',decodeURIComponent(token));
     await call('playlist/manipulate/tracks',body)
    }
   }catch(e){
    check();
    if(['login','limit'].includes(e.message))throw e;
    rejection=e
   }
  }
  if(write)phase='verify';
  // The playlist and heart list may commit at different times, even when
  // the write returned an error. Only repeat reads on a mismatching result.
  let ids;
  for(let attempt=0;attempt<2;attempt++){
   if(attempt){await new Promise(resolve=>setTimeout(resolve,650));check()}
   try{ids=await snapshot(pid)}
   catch(e){
    if(['login','limit'].includes(e.message))throw e;
    if(rejection)throw rejection;
    if(write&&!['incomplete','verify400'].includes(e.message))fail('unconfirmed');
    throw e
   }
   if(!write||matches(ids))break;
   if(attempt){
    if(rejection)throw rejection;
    fail('unconfirmed')
   }
  }
  check();cloud38.packet={owner,track,op,ids,pid,ok:true}
 })().catch(e=>{
  if(!same())return;
  let why=ctl.signal.aborted?'timeout':
    ['login','limit','list','rejected','rejected400','lookup400','verify400','incomplete','unconfirmed','timeout'].includes(e.message)?e.message:'network';
  if(phase==='verify'){
   if(why==='limit')why='verifyLimit';
   else if(why==='timeout')why='unconfirmed'
  }
  cloud38.packet={owner,track,op,pid,ok:false,why}
 }).finally(()=>{clearTimeout(timeout);if(same())cloud38.busy=false});
 return true
}
