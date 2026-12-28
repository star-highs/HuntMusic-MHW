const assert=require('node:assert/strict'),fs=require('fs'),vm=require('vm');
const bridge=fs.readFileSync(__dirname+'/bin/res_bili','utf8');
const home='https://www.bilibili.com/robots.txt';
const wait=()=>new Promise(resolve=>setImmediate(resolve));
const bv=i=>'BV1'+String(i).padStart(9,'0');
const item=(i,page=1)=>({title:'视频 '+i,author_name:'UP',duration:181,cover:'',
 history:{business:'archive',bvid:bv(i),page,part:'选集'}});
let owner=12,time=0,mode='normal',requests=[],user;
const run=vm.runInNewContext(bridge,{
 window:{},location:{href:home,protocol:'https:',hostname:'www.bilibili.com'},
 document:{createElement:()=>({set innerHTML(s){this.value=s}})},
 setTimeout,clearTimeout,AbortController,TextEncoder,URLSearchParams,Date:{now:()=>time},
 fetch:async(url,opts)=>{
  const u=new URL(url);
  assert.equal(u.origin,'https://api.bilibili.com');assert.equal(opts.credentials,'include');
  assert.ok(!opts.method||opts.method==='GET');
  const reply=(data,code=0)=>({ok:true,json:async()=>({data,code})});
  if(u.pathname==='/x/web-interface/nav')return owner?reply({isLogin:true,mid:owner,uname:'用户'+owner}):reply({},-101);
  requests.push(u);assert.equal(opts.cache,'no-store');
  if(mode==='null')return reply({list:null});
  if(u.pathname==='/x/v2/history/toview')return reply({list:mode==='empty'?[]:[
   {bvid:bv(9),title:'稍后',owner:{name:'作者'},videos:3,duration:20},
   {bvid:bv(9),title:'重复'},{bvid:bv(10),state:-1,title:'失效'}]});
  assert.equal(u.pathname,'/x/web-interface/history/cursor');
  assert.equal(u.searchParams.get('type'),'archive');assert.equal(u.searchParams.get('ps'),'30');
  if(mode==='empty')return reply({list:[]});
  if(mode==='limited')return reply({},-352);
  const page=Number(u.searchParams.get('max'))||0;
  if(page){
   assert.equal(u.searchParams.get('business'),'archive');
   assert.equal(u.searchParams.get('view_at'),String(1000-page))
  }
  const list=Array.from({length:page===3&&mode!=='long'?4:30},(_,i)=>item(page*30+i+1));
  if(page===0){
   list[0]=item(2,3);list[2]=item(2);list[3].history.business='live';list[4].history.bvid='bad'
  }
  if(mode==='retry'&&page===1)return reply({},-412);
  const next=mode==='loop'?1:page+1;
  return reply({cursor:{view_at:1000-next,max:next,business:'archive',ps:30},list})
 }
});
async function load(name){
 const pages=[];
 assert.equal(run('list:'+name),true);
 for(let i=0;i<20;i++){
  await wait();const packet=run('sync');if(packet.page)pages.push(packet.page);
  if(!packet.more)return pages
 }
 throw Error('timeout')
}
(async()=>{
 run('state');await wait();assert.equal(run('sync').uid,'12');
 assert.equal(requests.length,0);
 const batch=await load('history'),first=batch.at(-1);
 assert.equal(batch.length,3);assert.equal(batch[0].partial23,true);
 assert.equal(first.rows.length,87);assert.equal(first.owner13,'12');
 assert.equal(first.route,'list:history');assert.ok(first.older13);
 assert.deepEqual(Array.from(first.rows[0]),[bv(2)+'p3','视频 2 · P3 选集','UP','3:01',false,'','',-1]);
 assert.equal(first.rows[1][0],bv(2));assert.equal(first.rows[2][0],bv(6));
 let last=(await load('historyMore')).at(-1);assert.equal(last.rows.length,91);assert.equal(last.older13,false);
 assert.equal(last.rows.at(-1)[0],bv(94));
 const later=(await load('later'))[0];assert.equal(later.rows.length,2);
 assert.equal(later.rows[0][7],3);assert.equal(later.rows[1][4],true);
 mode='empty';assert.match((await load('later'))[0].error,/没有/);assert.match((await load('history'))[0].error,/没有/);
 mode='null';assert.match((await load('later'))[0].error,/没有/);assert.match((await load('history'))[0].error,/没有/);
 mode='long';last=(await load('history')).at(-1);
 for(let n=0;n<34&&last.older13;n++)last=(await load('historyMore')).at(-1);
 assert.equal(last.rows.length,3000);assert.ok(last.limited&&!last.older13);
 mode='limited';assert.match((await load('history'))[0].error,/频繁/);
 mode='loop';assert.equal((await load('history')).at(-1).older13,false);
 mode='retry';assert.equal((await load('history')).at(-1).limited,true);
 mode='normal';assert.equal((await load('historyMore')).at(-1).rows.length,91);
 const before=requests.length;owner=15;assert.match((await load('history'))[0].error,/变化/);
 assert.equal(requests.length,before);
 time+=190000;run('state');await wait();run('list:history');await wait();
 owner=16;time+=190000;run('state');await wait();assert.equal(run('sync').page,undefined);
 owner=0;time+=190000;run('state');await wait();assert.match((await load('history'))[0].error,/登录/);
 console.log('PASS read-only history and watch later, pagination, stale cursor, mixed records, episodes, limits, empty, retry and account change')
})().catch(e=>{console.error(e);process.exitCode=1});
