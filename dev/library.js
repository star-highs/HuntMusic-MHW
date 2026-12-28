// The original seven columns stay wire-compatible. Only this WebView sees the version hints.
function loadRows5(route,path,endpoint,type){
 lib.ctrl?.abort();
 const ctl=lib.ctrl=new AbortController(),owner=uid;
 Object.assign(lib,{cmd:route,sent:true,since:Date.now(),packet:null});
 const live=()=>lib.ctrl===ctl&&lib.cmd===route&&owner===($('.m-tophead a[href*="/user/home?id="]')?.href.match(/id=(\d+)/)?.[1]||'');
 const rows=[],ids=new Set(),meta5={};let title='',total=0;
 function add(a){
  const k=String(a?.id);
  if(!/^\d{1,15}$/.test(k)||!a.name||ids.has(k))return;
  const sec=Math.round((a.duration||a.dt||0)/1000),album=a.album||a.al||{};
  ids.add(k);
  rows.push([k,a.name,(a.artists||a.ar||[]).map(z=>z.name).join(' / '),Math.floor(sec/60)+':'+String(sec%60).padStart(2,'0'),false,album.picUrl||'',vipFee24(a.fee)]);
  meta5[k]={album:album.name||'',original:k,cloud:!!(a.pc||a.cloudSong),matched:a.matchId?String(a.matchId):null}
 }
 function publish(more,limited=false){
  if(live())lib.packet={route,rows:rows.slice(),title,total,meta5,cards:[],partial23:more,limited}
 }
 async function get(url){
  const timer=setTimeout(()=>ctl.abort(),7500);
  try{
   const r=await fetch(url,{signal:ctl.signal,credentials:'same-origin',mode:'same-origin',redirect:'error'});
   if(!r.ok)throw Error();
   const obj=await r.json();if(obj.code&&obj.code!==200)throw Error();return obj
  }finally{clearTimeout(timer)}
 }
 async function load(){
  if(type==='search'){
   for(let offset=0;offset<600&&live();offset+=60){
    const rec=(await get(endpoint.replace('offset=0','offset='+offset))).result;
    if(!live())return;
    const items=rec?.songs||[],start=rows.length;total=rec?.songCount||0;
    items.forEach(add);
    if(!rows.length)throw Error();
    const more=items.length>=60&&rows.length>start&&offset+60<600&&(!total||offset+60<total);
    publish(more,!more&&total>rows.length);if(!more)return;
    await new Promise(resolve=>setTimeout(resolve,420))
   }
  }else{
   const rec=(await get(endpoint)).playlist;if(!live()||!rec)throw Error();
   const items=rec.tracks||[],order=(rec.trackIds||[]).map(x=>String(x.id)).filter(x=>/^\d{1,15}$/.test(x));
   total=rec.trackCount||order.length||items.length;title=rec.name||'';
   const entries=new Map(items.map(a=>[String(a.id),a]));
   if(order.length<=items.length)items.forEach(add);
   else for(let start=0;start<order.length&&live();start+=100){
    const page=order.slice(start,start+100),need=page.filter(k=>!entries.has(k));
    if(need.length){
     const data=await get('/api/song/detail?ids='+encodeURIComponent('['+need.join(',')+']'));
     if(!live())return;
     for(const a of data.songs||[])entries.set(String(a.id),a)
    }
    const old=rows.length;for(const id of page)add(entries.get(id));
    if(rows.length===old&&need.length)throw Error();
    if(start+100<order.length)publish(true)
   }
   if(!rows.length)throw Error();
   publish(false,total>rows.length)
  }
 }
 load().catch(()=>{if(!live())return;if(rows.length)publish(false,true);else go(route,path)});
 return true
}
