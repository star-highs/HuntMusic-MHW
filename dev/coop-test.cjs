// Runs inside an offline combined WebView with synthetic media and messages.
module.exports=async function checkCoop(p,assert,service){
 if(service==='qq'){
  assert.deepEqual(await p.evaluate(()=>{
   receive({live:true,pulse:true,seq:stream,at:42,len:210,playing:true});
   return [webSeen,webTime,webRunning36]
  }),[true,42,true]);
 }
 if(service==='bi'){
  assert.equal(await p.evaluate(()=>{
   const id='BV1xx411c7mD';
   receive({live:{song:{by:'观众',text:id,rows:[[id,'视频','作者','',false,'','open']]}}});
   return liveTest.list.at(-1).id
  }),'BV1xx411c7mD');
 }
 if(service!=='ne')return;
 assert.deepEqual(await p.evaluate(()=>{
  let now=100;const nodes={},events=[];
  for(const id of ['1','2','3']){
   const send=(m,to)=>events.push({m,from:id,to});
   nodes[id]=coopTogether({self:()=>id,now:()=>now,rand:()=>.1,platform:()=>'ne',send,mine:()=>null,rate(){},adopt(){},apply(){},found(){}});
   nodes[id].join()
  }
  function flush(){
   while(events.length){
    const {m,from,to}=events.shift();
    for(const [k,v] of Object.entries(nodes))if(from!==k&&(k===to||to==='0'))v.on_packet(from,m)
   }
  }
  flush();nodes[3].play('ne',rows5(1)[0],[],'order');flush();
  const before=Object.values(nodes).map(n=>n.state.o);
  nodes[3].leave();flush();now+=7100;
  nodes[1].tick();flush();nodes[2].tick();flush();
  return [...before,nodes[1].state.o,nodes[2].state.o]
 }),['3','3','3','1','1']);
 assert.deepEqual(await p.evaluate(()=>{
  const incoming=(from,m)=>receive({coop:{state:2,self:'2',others:2,peers:[['1','甲'],['3','乙']],rx:[[from,JSON.stringify(m)]]}});
  const state=coopTest.together.state;
  incoming('1',{t:'add',song:rows5(11)[10],first:false});
  incoming('3',{t:'add',song:rows5(12)[11],first:true});
  const f=[queue.at(-2)[1],queue[priority38[0]][1]];
  incoming('1',{t:'s',s:{...state,by:'1',o:'1',r:99,p:'qq'}});
  f.push(coopTest.mismatch);
  incoming('1',{t:'s',s:{...state,by:'1',o:'1',r:100,p:'ne'}});
  const n=queue.length;liveTest.take({key:'guest',text:'曲目 50',rows:[rows5(51)[50]]});
  f.push(queue.length===n,liveTest.list.at(-1).state,messages.some(x=>x.startsWith('coop:send:1:1:')&&x.includes('"t":"add"')));
  coopTest.setMode(0);return f
 }),['曲目 10','曲目 11',true,true,'sent',true]);
 assert.deepEqual(await p.evaluate(()=>{
  coopTest.setMode(2);
  const pose=(x,map,q)=>{
   const data=[{t:'m',m:2},{t:'x',d:[x,0,0,map],q},{t:'v',p:'qq',k:1,on:true,pl:true,at:2,song:rows5(1)[0]}];
   receive({coop:{state:2,tick:true,quest:4,pose:[0,0,0,0,1,8],self:'2',peers:[['1','甲']],rx:data.map(m=>['1',JSON.stringify(m)])}});
   const v=coopTest.voices.get('1');return [v.far,v.apart,v.asked]
  };
  const results=[pose(6900,8,4),pose(7000,8,4),pose(200,8,5),pose(200,9,4),coopFalloff(69).gain>0,coopFalloff(70).gain,coopFalloff(71).gain];
  coopTest.setMode(0);return results
 }),[[69,false,false],[70,false,false],[null,true,false],[null,false,false],true,0,0]);
 assert.deepEqual(await p.evaluate(()=>{
  list5(7);choose(0);
  window.request8=(i,key)=>{receive({live:{song:{key,by:key,text:'曲目 '+i,rows:[rows5(i+1)[i]]}}});return liveTest.list.at(-1).state};
  send('one');const original=index;
  const a=[request8(71,'A'),request8(72,'A'),request8(73,'A'),request8(72,'B'),index===original,engine.loop];
  send('next');liveTest.tick();a.push(queue[index][1]);
  pageData({route,rows:rows5(50),cards:[],partial23:true});
  a.push(queue.some(t=>t[1]==='曲目 49'));
  send('next');liveTest.tick();a.push(queue.some(t=>t[1]==='曲目 71'));
  send('order');request8(74,'C');local=webTrack=false;
  for(let i=0;i<3;i++)liveTest.tick();
  a.push(queue[index][1],liveTest.list.some(x=>x.state==='fail'));
  send('next');liveTest.tick();
  for(let i=0;i<19;i++)request8(100+i,'u'+i);
  a.push(request8(121,'u21')); // One sent request from the guest still counts.
  coopTest.setMode(1);choose(0);liveTest.settle();request8(220,'coda');send('next');liveTest.tick();return a
 }),['wait','wait','many','same',true,true,'曲目 71',true,false,'曲目 74',true,'full']);
 console.log('PASS three participants, relay, handover, mismatch, reverb gates, live FIFO, failure, removal and caps');
}
