// Point requests only. Keep the search order and verify privileges by track ID.
// Search can return st=-1, pl=0 even for an authorized full recording.
if(key==='ask'){
 const [,n,what,word]=cmd.split(':');
 if(what!=='find'||!word)return false;
 const cache=lists40.recent9||(lists40.recent9=new Map());
 const strings=(...fields)=>fields.flat().filter(x=>typeof x==='string'&&x.trim()).slice(0,12).map(x=>x.slice(0,160));
 async function search9(){
  const stamp=Date.now(),term=uid+'\n'+word;
  for(const [k,v] of cache)if(stamp-v.at>45000)cache.delete(k);
  let tracks=cache.get(term)?.tracks;
  if(!tracks){
   if(stamp<lists40.cooldown9)throw Error('405');
   const result=await call40('/api/cloudsearch/pc?type=1&limit=30&offset=0&s='+word,null,0,5000);
   const seen=new Set();
   tracks=(result.result?.songs||[]).filter(a=>{
    const id=String(a?.id);
    if(!/^[1-9]\d{0,14}$/.test(id)||!a.name||seen.has(id))return false;
    seen.add(id);return true
   }).slice(0,30);
   if(!tracks.length)return {rows:[]};
   if(cache.size>=12)cache.delete(cache.keys().next().value);
   cache.set(term,{at:stamp,tracks})
  }
  // Recheck even on a cache hit. Privileges can change on login or logout.
  const byId=new Map();
  try{
   const body='c='+encodeURIComponent(JSON.stringify(tracks.map(a=>({id:Number(a.id)}))));
   const detail=await call40('/api/v3/song/detail',body,0,2800);
   for(const p of detail.privileges||[])if(Number.isFinite(p?.st)&&Number.isFinite(p.pl))byId.set(String(p.id),p)
  }catch{}
  const allowed=p=>Number.isFinite(p?.st)&&p.st>=0&&Number.isFinite(p.pl)&&p.pl>0;
  return {rows:tracks.map((a,i)=>{
   const t=song40(a),p=byId.get(t[0]),seconds=Math.floor((a.dt||a.duration||0)/1000);
   t[3]=Math.floor(seconds/60)+':'+String(seconds%60).padStart(2,'0');
   t[4]=!allowed(p||a.privilege);
   t[7]=0;
   t[8]={rank:i+1,album:a.al?.name||a.album?.name||'',kind:a.originCoverType||0,hot:a.pop||0,
    names:strings(a.tns,a.transNames,a.alia,a.alias),
    artists:strings(...(a.ar||a.artists||[]).flatMap(z=>[z.name,z.alias,z.tns])),
    blocked:!t[4]?'':p?'当前账号不可播':'权限未确认'};
   return t
  })}
 }
 lists40.ask.set(n,null);
 search9().then(data=>lists40.ask.set(n,data),e=>{
  if(['405','429'].includes(e.message))lists40.cooldown9=Date.now()+10000;
  lists40.ask.set(n,{why:'slow'})
 });
 return true
}
