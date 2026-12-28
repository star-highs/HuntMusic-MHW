const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const bin=process.argv[2]||path.join(__dirname,'bin');
const read=name=>fs.readFileSync(path.join(bin,name),'utf8');
const ui=read('res_ui'),coop=read('res_coop');
function between(source,start,end){
 const a=source.indexOf(start),b=source.indexOf(end,a);
 assert.ok(a>=0&&b>a,'Missing player code '+start);
 return source.slice(a,b);
}
const queueCode=between(ui,'const idOK=','function clearEvents(')
 +between(ui,'function ordered38(','function enqueue38(')
 +between(ui,'let random32=null;','let pagePrefix8=');
const episodeCode=between(coop,'const known=new Map(),drawn=','const begin=i=>');
assert.match(episodeCode,/window\.hudEpisode5=/);
const hud=fs.readFileSync(path.join(__dirname,'hud-next.js'),'utf8');
assert.ok(coop.includes(hud.trim()),'Rebuild the player before running the HUD queue test');

// Use the production advancement and Bilibili episode functions. Compare the
// predicted row against the next selection, checking that peeking changes nothing.
function player(rows,{qq=false,bili=false,start=0}={}){
 let calls=0;
 const math=Object.create(Math);
 math.random=()=>{calls++;return .65};
 const window={};
 const p=Function('window','Math','QQ','queue','index',`
   let priority38=[],order='order',queueRoute='';
   const stamp=String;
   const BILI=${bili};
   ${between(ui,'const library10=','const label10=')}
   tagRows10({rows:queue},library10());
   ${queueCode}
   ${bili?episodeCode:''}
   ${hud}
   return {
    mode(x){order=x;reset32(index)},
    first(i){priority38.push(i)},
    peek:hudNext5,plan:planned32,
    step(dir=1){index=advance32(dir);return queue[index]},
    snapshot(){return JSON.stringify([queue,index,priority38,order,random32,${bili?'[...drawn],whole':''}],(k,v)=>v instanceof Set?[...v]:v)},
    ${bili?`
      parts(t){known.set(t[0],[['片头',50],['正片',240],['片尾',40]])},
      start(t,n){whole={row:t,now:piece(t,n)};queue[index]=whole.now},
      prepare:upNext
    `:''}
   }
 `)(window,math,qq,rows.slice(),start);
 p.expect=(id,title)=>{
  const before=p.snapshot(),seed=calls;
  for(let i=0;i<12;i++){
   const t=p.peek();
   if(id==null)assert.equal(t,null);
   else assert.equal(t?.[0],id);
   if(title)assert.equal(t[1],title);
  }
  assert.equal(calls,seed,'HUD must not draw random numbers');
  assert.equal(p.snapshot(),before,'HUD must not change the playlist');
 };
 p.window=window;
 return p;
}
const a=['11','曲目甲','作者甲'],b=['22','曲目乙','作者乙'],c=['33','曲目丙','作者丙'];
const bad=['44','不可用','',0,true],bv=['BV1234567890','合集','作者','',false,'','',3];
player([],{start:-1}).expect(null);
player([a,bad]).expect(null);
player([a,b],{start:1}).expect('11');
player([a,bad,bv]).expect(bv[0]);
player([['qq001'],a,['qq002']],{qq:true}).expect('qq002');
let p=player([a,b,c,bv]);
p.first(3);p.first(2);
p.expect(bv[0]);assert.equal(p.step(),bv);
p.expect('33');assert.equal(p.step(),c);
p.first(0);p.mode('one');p.expect(null);
p.window.client7={active:true};p.mode('order');p.expect(null);
p.window.client7.active=false;p.expect('11');
console.log('PASS HUD next ordered, wrap, unavailable, QQ, mixed-source priority, single loop, desktop');

p=player([a,b,c,bv]);
p.mode('shuffle');
for(let i=0;i<3;i++){
 const next=p.peek();
 assert.ok(next);p.expect(next[0]);assert.equal(p.step(),next);
}
p.expect(null); // no preview yet for the next shuffle round
p.plan();p.expect(p.peek()[0]);
const next=p.step();
p.step(-1);p.expect(next[0]);assert.equal(p.step(),next);
p.first(1);p.expect(b[0]);assert.equal(p.step(),b);
console.log('PASS HUD next shuffle, refill, forward history, no random consumption');

p=player([bv,b],{bili:true});p.parts(bv);p.start(bv,1);
p.expect(bv[0]+'p2','正片');p.first(1);p.expect('22');
p=player([a,bv],{bili:true});p.parts(bv);
p.expect(bv[0],'片头');p.mode('shuffle');
p.expect(null);const episode=p.prepare();
p.expect(episode[0],'正片');
p=player([bv],{bili:true});p.start(bv,3);p.mode('shuffle');p.expect(null);
p=player([a,c]);const state={song:a,up:[bv],od:'shuffle',o:'host'};
p.window.coopTest={together:{state,on:true,alive:()=>true,leading:()=>false}};
p.expect(bv[0]);state.od='one';p.expect(null);
state.od='order';state.up=[];p.expect(null);
console.log('PASS HUD next Bilibili parts, random episodes, priority override, synchronized host queue');
