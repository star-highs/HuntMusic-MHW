// Keep the two directories independent. A long followed directory should not
// delay created folders or cause a request for the user's watch-later list.
 function favorites143(route,id=''){
  const owner13=me?.uid,token=route+'@'+owner13;
  if(!owner13||!login)return open(route,async put=>put({error:'请先登录哔哩哔哩'}));
  if(running.has(token))return true;
  running.add(token);
  const live=()=>login&&me?.uid===owner13;
  const put=page=>{if(live())out.push({route,owner13,rows:[],cards:[],...page})};
  (async()=>{
   const nav=await get('/x/web-interface/nav');
   if(!live())return;
   if(!nav?.isLogin||String(nav.mid)!==owner13){
    await who();put({error:'账号已变化，请重新登录后刷新'});return
   }
   if(id){
    if(id[0]==='s')await season(id.slice(1),put,live);
    else await folder(id.replace(/^f/,''),put,live);
    return
   }
   const followed=route==='list:followed',kind=followed?'collected':'created';
   const cards=[],seen=new Set(),pages=new Set();
   let skipped143=0,shown=0;
   const publish=flags=>put({cards:cards.slice(),skipped143,...flags});
   for(let pn=1;pn<=100;pn++){
    let d;
    try{
     d=await get('/x/v3/fav/folder/'+kind+'/list',{up_mid:owner13,pn,ps:20,...(followed?{platform:'web'}:{})});
     if(!live())return;
     if(!Array.isArray(d?.list)&&!(d?.list===null&&!d.has_more&&!Number(d.count)))throw fail(-400);
    }catch(e){
     if(!cards.length||e.code===-101)throw e;
     publish({limited:true,reason143:why(e)});return
    }
    const list=d.list||[],stamp=list.map(f=>[f?.type,f?.id].join('/')).join(',');
    if(pages.has(stamp)){publish({limited:true});return}
    pages.add(stamp);
    for(const f of list){
     const type=Number(f?.type),season=followed&&type===21;
     const rawId=String(f?.id||''),key=(season?'s':followed?'f':'')+rawId;
     if(!/^[1-9]\d{0,18}$/.test(rawId)||typeof f.title!=='string'||!f.title.trim()||
        (followed&&type!==11&&!season)){skipped143++;continue}
     if(seen.has(key))continue;
     seen.add(key);
     if(followed&&(+f.state===1||/^该(合集|收藏夹)已失效$/.test(f.title))){skipped143++;continue}
     const name=text(f.title),cover=typeof f.cover==='string'?img(f.cover,320):'';
     cards.push([key,name,cover,season?'合集':followed?'收藏夹':'创建',
       Math.max(0,Number(f.media_count)||0),text(f.upper?.name)])
    }
    const more=d.has_more==null?pn*20<Number(d.count):!!d.has_more;
    if(!more){publish({});return}
    if(!list.length||pn===100){publish({limited:true});return}
    // Send the first useful page immediately, then grow geometrically.
    if(cards.length&&(!shown||cards.length>=Math.max(60,shown*2))){
     shown=cards.length;publish({partial23:true})
    }
   }
  })().catch(async e=>{
   if(e.code===-101&&live())await who();
   put({error:why(e)})
  }).finally(()=>running.delete(token));
  return true
 }

 const usable=m=>+m.type===2&&!(m.attr&1)&&m.title&&m.title!=='已失效视频'&&REST.test(m.bvid||m.bv_id||'');
 const stopRetry143=e=>[-101,-352,-400,-403,-404,-412,400,403,404,412,429,11010].includes(e.code);
 // 第 2 页起三页一组并行读，按顺序拼起来边到边给。每次至少多一倍才给，避免反复传整份
 async function spread(last,load,put,live){
  const got=[];let next=2,shown=0,broken=false;
  const work=async()=>{
   while(next<=last&&!broken&&live()){
    const pn=next++;
    for(let bad=0;;bad++){
     if(!live()||broken)return;
     try{got[pn-2]=await load(pn);break}
     catch(e){
      if(!live()||bad>=2||stopRetry143(e)){broken=true;return}
      await wait(1500*(bad+1))
     }
    }
    let n=0;while(got[n])n++;
    const all=got.slice(0,n).flat();
    if(n<last-1&&all.length>=Math.max(80,shown*2)){shown=all.length;put(all,true)}
   }
  };
  await Promise.all([work(),work(),work()]);
  let n=0;while(got[n])n++;
  return {rows:got.slice(0,n).flat(),whole:n>=last-1}
 }
 async function folder(id,put,live){
  const load=pn=>get('/x/v3/fav/resource/list',{media_id:id,pn,ps:40,platform:'web'});
  const read=d=>(d.medias||[]).filter(Boolean).map(m=>usable(m)?
   row(m.bvid||m.bv_id,m.title,m.upper?.name,m.duration,false,m.cover,m.page||m.videos):
   [m.bvid||m.bv_id||'x'+m.id,text(m.title||'已失效视频'),text(m.upper?.name),clock(m.duration),true,'','',1]);
  let d;
  try{d=await load(1)}catch(e){
   if(stopRetry143(e))throw e;
   await wait(1500);if(!live())return;
   d=await load(1)
  }
  const title=text(d.info?.title),total=d.info?.media_count||0,rows=read(d),last=d.has_more?Math.min(125,Math.max(2,Math.ceil(total/40))):1;
  if(!rows.length&&last<2){put({error:'这个收藏夹里还没有视频',title});return}
  if(last<2){put({rows,title,total});return}
  if(rows.length)put({rows:rows.slice(),title,total,partial23:true});
  const rest=await spread(last,async pn=>read(await load(pn)),more=>put({rows:rows.concat(more),title,total,partial23:true}),live);
  put({rows:rows.concat(rest.rows),title,total,...(rest.whole&&total<=5000?{}:{limited:true})})
 }
 async function season(id,put,live){                          // 订阅的合集
  const load=pn=>get('/x/space/fav/season/list',{season_id:id,pn,ps:20});
  const read=d=>(d.medias||[]).filter(Boolean).map(x=>row(x.bvid||x.bv_id,x.title||'已失效视频',
    x.upper?.name||d.info?.upper?.name,x.duration,!x.title||x.title==='已失效视频'||x.state<0,x.cover,x.page||x.videos||1));
  const d=await load(1),title=text(d.info?.title),total=d.info?.media_count||0,rows=read(d),last=Math.min(50,Math.ceil(total/20));
  if(!unique(rows).length){put({error:'这个合集中还没有可播放的视频',title});return}
  let rest={rows:[],whole:true};
  if(last>1&&rows.length<total&&d.has_more!==false){
   put({rows:unique(rows),title,total,partial23:true});
   rest=await spread(last,async pn=>read(await load(pn)),more=>put({rows:unique(rows.concat(more)),title,total,partial23:true}),live)
  }else if(rows.length>50)put({rows:unique(rows),title,total:rows.length,partial23:true});   // 先给出来，再补集数
  if(!live())return;
  const entries=unique(rows.concat(rest.rows));
  await counts(entries.filter(t=>!t[4]&&t[7]===1),live);
  put({rows:entries,title,total,...(rest.whole&&(total<=1000||rows.length>=total||d.has_more===false)?{}:{limited:true})})
 }
