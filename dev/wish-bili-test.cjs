// Verify the embedded request script using a first page of video metadata.
// No navigation, playback, account or media URLs are needed.
const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const bridge=fs.readFileSync(__dirname+'/bin/res_bili','utf8');
const list=Array.from({length:20},(_,i)=>({
 bvid:'BV1'+String(i+1).padStart(9,'0'),type:'video',title:'曲目 '+(i+1),
 duration:i===0?'0:35':i===1?'15:00':'4:10',author:'发布者'
}));
const searches=[];
const run=vm.runInNewContext(bridge,{
 window:{},location:{protocol:'https:',hostname:'www.bilibili.com'},
 document:{createElement:()=>({set innerHTML(s){this.value=s}})},
 setTimeout,clearTimeout,AbortController,TextEncoder,URLSearchParams,
 fetch:async url=>{
  const {pathname,searchParams}=new URL(url);
  const reply=(data,code=0)=>({ok:true,json:async()=>({code,data})});
  switch(pathname){
   case '/x/web-interface/nav':return reply({},-101);
   case '/x/web-interface/wbi/search/type':
    searches.push(searchParams);
    if(searchParams.get('keyword')==='limited')return reply({},-352);
    return reply({result:[...list.slice(0,4),list[2],{type:'user'},...list.slice(4)]});
   case '/x/article/cards':return reply({[list[2].bvid]:{videos:5}});
   case '/x/web-interface/view':return reply({...list[2],videos:5,duration:255});
   default:throw Error(pathname)
  }
 }
});
async function ask(word){
 assert.equal(run('ask:W1:find:'+encodeURIComponent(word)),true);
 for(let i=0;i<50;i++){
  await new Promise(resolve=>setTimeout(resolve,5));
  const packet=run('got:W1');
  if(packet){assert.equal(run('got:W1'),null);return packet}
 }
 throw Error('no reply')
}
(async()=>{
 const word='歌名 歌手 + & #';
 const {rows}=await ask(word),[query]=searches;
 assert.equal(searches.length,1);
 assert.equal(query.get('keyword'),word);
 assert.equal(query.get('page'),'1');assert.equal(query.has('tids'),false);
 assert.deepEqual(Array.from(rows,t=>t[0]),list.map(v=>v.bvid));
 assert.ok(rows.every((t,i)=>t[8].rank===i+1));
 assert.equal(rows[0][3],'0:35');assert.equal(rows[1][3],'15:00');assert.equal(rows[2][7],5);
 const direct=await ask(list[2].bvid);
 assert.equal(direct.rows.length,1);assert.equal(direct.rows[0][0],list[2].bvid);assert.equal(direct.rows[0][7],5);
 assert.equal(searches.length,1);
 assert.equal((await ask('limited')).why,'slow');assert.equal(searches.length,2);
 console.log('PASS Bilibili first-page order, no category filter, duplicate, short/long, parts, direct BV, no retry on rate limit')
})().catch(e=>{console.error(e);process.exitCode=1});
