// Exercise coop8's embedded fetchers with metadata-only, out-of-order responses.
const assert=require('node:assert/strict'),vm=require('node:vm'),fs=require('node:fs');
const script=fs.readFileSync(__dirname+'/bin/res_bridge','utf8');
const song=i=>({id:i,name:'同名',duration:258000,album:{name:'专辑 '+i},artists:[{name:'歌手'}],fee:0});
let calls=[],slow,detailMode='normal';
const lib={},tab={__huntLib8:lib};
const run=vm.runInNewContext(script,{
 window:tab,location:{origin:'https://music.163.com'},AbortController,
 document:{querySelector:s=>s==='#g_player'?{querySelector(){}}:null,querySelectorAll:()=>[]},
 setTimeout,clearTimeout,fetch:async (url,init)=>{
  calls.push(url);let obj;
  if(url.includes('playlist/detail')){
   const count=Number(url.match(/id=(\d+)/)[1]);
   obj={playlist:{name:'列表',trackIds:Array.from({length:count},(_,i)=>({id:i+1}))}};
  }else if(url.includes('song/detail')){
   const ids=JSON.parse(decodeURIComponent(init.body.slice(2)));
   if(detailMode==='incomplete')ids.splice(1,1);
   if(ids[0].id==='101')await new Promise(r=>setTimeout(r,6));
   if(detailMode==='failed')throw Error('offline');
   obj={songs:ids.reverse().map(a=>song(a.id)),privileges:ids.map(({id})=>({
    id,st:0,pl:detailMode==='denied'&&id===33367332?0:999000
   }))};
  }else if(url.includes('cloudsearch')){
   if(url.endsWith('=slow'))await new Promise(r=>{slow=r});
   const next=url.includes('offset=100');
   if(url.endsWith('=limited'))return {ok:true,json:async()=>({code:405})};
   let songs=next?[song(100),song(101)]:Array.from({length:100},(_,i)=>song(i+1));
   if(url.includes('limit=30')){
    // Signed-in cloudsearch and v3/detail gave conflicting permissions
    // for these exact recordings. Reverse the detail array to check ID joins.
    songs=[{id:33367332,name:'もうじき夏が終わるから',dt:312293,ar:[{name:'n-buna'},{name:'初音ミク'}],
            tns:['因为夏日将终'],al:{name:'花と水飴、最終電車'},pop:95,fee:0},
           {id:26440340,name:'アヤノの幸福理論',dt:337734,tns:['文乃的幸福理论'],fee:1},
           {id:26440343,name:'サマータイムレコード',dt:275440,tns:['夏令时记录'],fee:1}]
          .map(a=>({...a,privilege:{st:-1,pl:0}})).concat([song(1),song(1),{id:'x'},...songs]);
    songs[3].privilege={st:0,pl:320000};
   }
   obj={result:{songs,songCount:101}};
  }else throw Error(url);
  return {ok:true,json:async()=>({code:200,...obj})};
 }
});
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function shelfBatches(){
 let uid='7';
 const requests=[],win={},accountSelector='.m-tophead a[href*="/user/home?id="]';
 const fetch=(url,opts)=>{
  if(url.includes('user/detail'))return Promise.resolve({ok:false});
  assert.ok(url.includes('user/playlist?uid='+uid));
  return new Promise(resolve=>requests.push({offset:Number(url.split('offset=')[1]),signal:opts.signal,resolve}))
 };
 const read=vm.runInNewContext(script,{
  window:win,location:{origin:'https://music.163.com'},AbortController,setTimeout,clearTimeout,fetch,
  document:{querySelector:s=>s==='#g_player'?{querySelector(){}}:s===accountSelector?{href:'/user/home?id='+uid}:
    s==='.m-tophead .head img'?{src:''}:null,querySelectorAll:()=>[]}
 });
 async function reply(offset,count=100,more=true){
  const r=requests.shift();assert.equal(r.offset,offset);
  const playlist=Array.from({length:count},(_,i)=>({
   id:1+offset+i,name:'歌单 '+i,...(i===0?{creator:{userId:7}}:i===1?{}:{userId:i<48?7:22})
  }));
  if(offset===200)playlist.unshift({id:200,name:'重复'});
  r.resolve({ok:count!==0,json:async()=>({code:200,playlist,more})});await sleep(0)
 }
 assert.equal(read('mine'),true);
 await reply(0);
 const first=read('sync').page;
 assert.equal(first.cards.length,100);assert.equal(first.partial23,true);
 assert.deepEqual([first.cards[0][3],first.cards[1][3],first.cards[48][3]],['创建','','收藏']);
 await reply(100);
 assert.equal(read('sync').page.cards.length,200);
 await reply(200,24,false);
 const all=read('sync').page;
 assert.equal(first.cards.length,100);assert.ok(!all.partial23);
 assert.equal(all.cards.length,224);assert.ok(all.cards.every((c,i)=>c[0]===String(i+1)));
 read('mine');await reply(0);await reply(100,0);
 const partial=read('sync').page;
 assert.ok(partial.partial23&&partial.limited&&partial.cards.length===100);
 read('mine');await reply(0);uid='22';
 assert.equal(read('sync').page,undefined);assert.ok(requests[0].signal.aborted);
 await reply(100);assert.equal(read('sync').page,undefined);
 read('mine');await reply(0,50,false);
 const fresh=read('sync').page;
 assert.deepEqual([fresh.cards[0][3],fresh.cards[48][3]],['收藏','创建']);
 assert.equal(requests.length,0);
 console.log('PASS progressive cloud playlists, interrupted pages and account isolation')
}
(async()=>{
 await shelfBatches();
 for(const count of [49,50,51,500,5000]){
  calls=[];run('list:'+count);run('list:'+count);
  for(let i=0;i<80&&tab.__hmLists.busy.size;i++)await sleep(5);
  const pages=tab.__hmLists.out.splice(0),last=pages.at(-1);
  assert.equal(last.rows.length,count);assert.ok(!last.partial23&&!last.limited);
  assert.equal(calls.length,2+Math.ceil(Math.max(0,count-100)/400));
  for(const p of pages)assert.ok(p.rows.every((r,i)=>r[0]===String(i+1)&&r.length===7));
 }
 detailMode='incomplete';run('list:4');
 for(let i=0;i<80&&tab.__hmLists.busy.size;i++)await sleep(5);
 const partial=tab.__hmLists.out.splice(0).at(-1);
 assert.ok(partial.limited&&!partial.partial23);
 assert.deepEqual(Array.from(partial.rows,t=>t[0]),['1','3','4']);
 detailMode='normal';
 run('search:slow');run('search:test');await sleep(20);slow();await sleep(20);
 assert.equal(lib.packet.route,'search:test');assert.equal(lib.packet.rows.length,101);
 calls=[];
 async function ask(n,term='demo'){
  assert.equal(run('ask:'+n+':find:'+term),true);
  for(let i=0;i<30;i++){
   await sleep(5);
   const packet=run('got:'+n);
   if(packet){assert.equal(run('got:'+n),null);return packet}
  }
  throw Error('no reply')
 }
 const {rows}=await ask('L1');
 assert.equal(rows.length,30);assert.equal(new Set(rows.map(t=>t[0])).size,30);
 assert.equal(calls.length,2);
 assert.equal(rows[0][8].names[0],'因为夏日将终');assert.equal(rows[0][8].album,'花と水飴、最終電車');
 assert.equal(rows[1][3],'5:37');assert.equal(rows[1][6],'vip');
 assert.ok(rows.every((t,i)=>!t[4]&&t[8].rank===i+1));
 detailMode='denied';
 const blocked=await ask('L2');
 assert.equal(calls.length,3); // Reuse search only, always check current grants.
 assert.ok(blocked.rows[0][4]&&!blocked.rows[1][4]);assert.equal(blocked.rows[0][8].blocked,'当前账号不可播');
 detailMode='failed';
 const degraded=await ask('L3');
 assert.equal(degraded.rows[0][8].blocked,'权限未确认');
 assert.ok(degraded.rows[0][4]&&!degraded.rows[3][4]);
 assert.equal((await ask('L4','limited')).why,'slow');
 const afterLimit=calls.length;
 assert.equal((await ask('L5','new')).why,'slow');
 assert.equal(calls.length,afterLimit);
 console.log('PASS coop8 bridge batches, order, duplicate prevention, late search, live request');
})().catch(e=>{console.error(e);process.exitCode=1});
