// Run the embedded service against metadata-only fixtures. No profile or network.
const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const script=fs.readFileSync(__dirname+'/bin/res_bili','utf8');
const wait=()=>new Promise(r=>setImmediate(r));
const folder=(id,type=11,extra={})=>({id,fid:9000+id,type,title:'标题 '+id,
 upper:{name:'作者 '+id},media_count:4,cover:'//i0.hdslb.com/cover.jpg',...extra});
const bv=n=>'BV1'+String(n).padStart(9,'0');
const video=(id,extra={})=>({bvid:bv(id),title:'视频 '+id,type:2,duration:81,page:1,upper:{name:'作者'},...extra});
const nav='/x/web-interface/nav',created='/x/v3/fav/folder/created/list',followed='/x/v3/fav/folder/collected/list',
 season='/x/space/fav/season/list',contents='/x/v3/fav/resource/list',counts='/x/article/cards';
const calls=[],unexpected=[];
let now=0,uid=73,respond;
const ok=(data,code=0)=>({ok:true,json:async()=>({data,code})});
const run=vm.runInNewContext(script,{
 window:{},location:{protocol:'https:',hostname:'www.bilibili.com',href:'https://www.bilibili.com/robots.txt'},
 document:{createElement:()=>({set innerHTML(v){this.value=v}})},
 Date:{now:()=>now},URLSearchParams,TextEncoder,AbortController,setTimeout,clearTimeout,
 fetch:async(url,opts)=>{
  const u=new URL(url),path=u.pathname,q=Object.fromEntries(u.searchParams);
  try{
   assert.equal(u.origin,'https://api.bilibili.com');assert.ok(!opts.method||opts.method==='GET');
   assert.equal(opts.credentials,'include');if(path!==counts)assert.equal(opts.cache,'no-store');
   if(path===nav)return uid?ok({mid:uid,isLogin:true,uname:'测试'}):ok({},-101);
   assert.ok([created,followed,season,contents,counts].includes(path),path);
   if([created,followed].includes(path)){
    assert.equal(q.up_mid,String(uid));assert.equal(q.ps,'20');
    if(path===followed)assert.equal(q.platform,'web')
   }
   calls.push([path,q]);return await respond(path,q)
  }catch(e){unexpected.push(e.message);return ok({},-403)}
 }
});
async function drain(){
 const pages=[];
 for(let n=0;n<35;n++){
  await wait();const m=run('sync');if(m.page)pages.push(m.page);
  if(!m.more)return pages
 }
 throw Error('Page did not finish')
}
async function load(route,fn){
 calls.length=0;respond=fn;assert.equal(run(route),true);
 const pages=await drain();
 assert.deepEqual(unexpected,[]);
 pages.forEach(p=>{assert.equal(p.route,route);if(uid)assert.equal(p.owner13,String(uid))});
 return pages
}
(async()=>{
 run('state');await wait();assert.equal(run('sync').uid,'73');assert.equal(calls.length,0);
 let pages=await load('mine',(path,q)=>{
  assert.equal(path,created);return ok({list:[folder(+q.pn)],has_more:q.pn==='1'})
 });
 assert.equal(pages.length,2);assert.equal(pages[0].partial23,true);
 assert.deepEqual(Array.from(pages.at(-1).cards,t=>t[0]),['1','2']);
 // Same numeric ID across types, a duplicate, unavailable records, an ID
 // outside the route grammar and a missing item cannot break their neighbours.
 const route='list:followed';
 pages=await load(route,(path,q)=>{
  assert.equal(path,followed);
  return ok(q.pn==='1'?{list:[null,folder(5,21),folder(5),folder(5,21),folder(9,21,{state:1}),
   folder(8,21,{title:'该合集已失效'}),folder('x'),folder(6,51)],has_more:true}:
   {list:[folder(5),folder(7,'21'),folder(11,11,{cover:null})],has_more:false})
 });
 assert.deepEqual(pages.map(p=>p.cards.length),[2,4]);assert.equal(pages[1].skipped143,5);
 assert.deepEqual(Array.from(pages[1].cards,t=>t[0]),['s5','f5','s7','f11']);
 assert.deepEqual(Array.from(pages[1].cards,t=>t[3]),['合集','收藏夹','合集','收藏夹']);
 assert.equal(pages[0].cards[0][5],'作者 5');assert.match(pages[0].cards[0][2],/^https:\/\/i0\.hdslb\.com/);
 const large=await load(route,(_,q)=>{
  const pn=+q.pn;
  return ok({count:445,list:Array.from({length:pn===23?5:20},(_,i)=>folder((pn-1)*20+i+1,21))})
 });
 assert.equal(calls.length,23);assert.equal(large.at(-1).cards.length,445);
 assert.equal(large[0].cards.length,20);assert.ok(large.length<8);assert.ok(!large.at(-1).partial23);
 for(const id of ['list:f0','list:s-1','list:f2?','list:f','list:x2'])assert.equal(run(id),false);
 const songs=await load('list:s5',(path,q)=>{
  if(path===counts)return ok({[bv(2)]:{videos:4}});
  assert.equal(path,season);assert.equal(q.season_id,'5');assert.equal(q.ps,'20');
  return ok({info:{title:'合集',media_count:3},medias:[video(1,{page:3}),video(2),video(3,{state:-1})]})
 });
 assert.deepEqual(Array.from(songs.at(-1).rows,t=>[t[0],t[7],t[4]]),
  [[bv(1),3,false],[bv(2),4,false],[bv(3),1,true]]);
 const paged=await load('list:s6',(path,q)=>{
  if(path===counts)return ok({});
  return ok({info:{title:'系列',media_count:21},medias:q.pn==='1'?Array.from({length:20},(_,i)=>video(i+1)):[video(20),video(21)]})
 });
 assert.deepEqual(paged.map(p=>p.rows.length),[20,21]);assert.equal(paged[0].partial23,true);
 for(const command of ['list:f5','list:5']){
  const p=await load(command,(path,q)=>{
   assert.equal(path,contents);assert.equal(q.media_id,'5');assert.equal(q.platform,'web');
   return ok({info:{title:'收藏夹',media_count:41},has_more:q.pn==='1',medias:q.pn==='1'?
    [video(1,{page:3}),video(2,{attr:1}),null,video(3,{type:12})]:[video(4,{bvid:'',bv_id:bv(4)})]})
  });
  assert.equal(p[0].partial23,true);
  assert.deepEqual(Array.from(p.at(-1).rows,t=>[t[0],t[4],t[7]]),
   [[bv(1),false,3],[bv(2),true,1],[bv(3),true,1],[bv(4),false,1]])
 }
 const empty=(await load(route,()=>ok({list:null,count:0})))[0];assert.ok(!empty.error&&!empty.cards.length);
 const failed=(await load(route,()=>ok({},-352)))[0];assert.match(failed.error,/频繁/);
 const interrupted=await load(route,(_,q)=>q.pn==='1'?ok({list:[folder(3)],has_more:true}):ok({},-412));
 assert.equal(interrupted.at(-1).cards.length,1);assert.ok(interrupted.at(-1).limited);
 const loop=await load(route,()=>ok({list:[folder(3)],has_more:true}));assert.ok(loop.at(-1).limited);assert.equal(calls.length,2);
 const denied=await load('list:f7',()=>ok({},-403));assert.match(denied[0].error,/权限/);assert.equal(calls.length,1);
 // In-flight output and a queued result from an old owner must both disappear.
 let done;
 respond=()=>new Promise(resolve=>{done=resolve});calls.length=0;
 run(route);run(route);await wait();assert.equal(calls.length,1);
 uid=99;now+=200000;run('state');await wait();
 done(ok({list:[folder(22)],has_more:true}));assert.deepEqual(await drain(),[]);assert.equal(calls.length,1);
 respond=()=>ok({list:[folder(22)]});run(route);await wait();
 uid=100;now+=200000;run('state');await wait();
 assert.equal(run('sync').page,undefined);
 uid=0;now+=200000;run('state');await wait();
 assert.match((await load(route,()=>ok({})))[0].error,/登录/);
 assert.deepEqual(unexpected,[]);
 console.log('PASS Bilibili read-only directories, first batch, 445 entries, collision, invalidation, details, parts, error and owner isolation')
})().catch(e=>{console.error(e);process.exitCode=1});
