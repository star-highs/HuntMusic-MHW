// Run against exported player pages. No connections to music providers.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {chromium}=require('playwright');
(async()=>{
 const dir=path.resolve(process.argv[2]||path.join(__dirname,'bin'));
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const platform of ['ne','bi','qq']){
   const p=await browser.newPage({viewport:{width:1360,height:768}});
   const errors=[];p.on('pageerror',e=>errors.push(e.message));
   await p.route('**/*',r=>r.abort());
   await p.evaluate(()=>{
    window.sent=[];window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:s=>sent.push(s),addEventListener:(type,fn)=>window.receive=data=>fn({data})};
    const proto=HTMLMediaElement.prototype;
    proto.play=async function(){this.on=true};proto.pause=function(){this.on=false};proto.load=()=>{};
    Object.defineProperties(proto,{src:{get(){return this.url},set(v){this.url=v}},readyState:{get:()=>4},paused:{get(){return !this.on}},duration:{get:()=>240}});
   });
   await p.setContent(fs.readFileSync(path.join(dir,platform+'.html'),'utf8'));
   assert.deepEqual(errors,[]);
   assert.deepEqual(await p.evaluate(platform=>{
    receive({access17:'ready'});receive({ready:true,user:'测试',uid:'123'});
    const rows=Array.from({length:5000},(_,i)=>[(platform==='bi'?'BV':platform==='qq'?'qq':'')+(1000000000+i),'曲目 '+i,'歌手','4:00',false,'','open']);
    route='list:5000';pageData({route,title:'长队列',rows,cards:[]});choose(3600);
    if(catalog.size!==3000||catalog.has(rows[1999][0])||catalog.get(rows[2000][0])!==rows[2000]||
       catalog.get(rows[4999][0])!==rows[4999]||source10(rows[3600])!==platform)throw Error('catalog or source');
    window.drawer=$('items38');window.slot=i=>drawer.querySelector('[data-pos="'+i+'"]');
    panel38(true);
    const y=slot(3600)?.getBoundingClientRect().top-drawer.getBoundingClientRect().top;
    return [Math.round(y),drawer.scrollHeight,drawer.childElementCount<48,!!slot(3600)?.classList.contains('active38')];
   },platform),[124,310000,true,true]);
   assert.deepEqual(await p.evaluate(()=>{
    const kept=slot(3603),next=kept.querySelector('.next38');
    next.click();
    const flags=[kept===slot(3603),next.textContent,next.getAttribute('aria-pressed')];
    next.click();mark();audioCommand('next');
    flags.push(next.textContent,kept===slot(3603),index,
      slot(3600).lastElementChild.lastElementChild.disabled,slot(3601).lastElementChild.lastElementChild.disabled,
      drawer.querySelectorAll('.active38').length);
    slot(3602).lastElementChild.lastElementChild.click();
    flags.push(slot(3602).querySelector('span').textContent);
    slot(3602).firstElementChild.click();
    flags.push(queue[index][1]);
    queue[3604][4]=true;queue[3604][1]='已失效';mark();
    flags.push(slot(3604).firstElementChild.disabled,slot(3604).querySelector('span').textContent);
    return flags
   }),[true,'优先 1','true','下一首',true,3601,false,true,1,'曲目 3603','曲目 3603',true,'已失效']);
   assert.deepEqual(await p.evaluate(()=>{
    const check=[];
    for(const i of [0,1,10,15,17,12,7,1,0,1234,1242,1230,100,4988,4998,3600]){
     drawer.scrollTop=i*62;drawer.dispatchEvent(new Event('scroll'));
     const list=Array.from(drawer.querySelectorAll('.item38'),r=>+r.dataset.pos);
     const first=Math.floor(drawer.scrollTop/62),last=Math.ceil((drawer.scrollTop+drawer.clientHeight)/62)-1;
     if(list[0]>first||list.at(-1)<last||list.some((j,k)=>j!==list[0]+k||!slot(j).querySelector('span').textContent.endsWith(queue[j][1])))check.push(i)
    }
    panel38(false);return check
   }),[]);
   await p.setViewportSize({width:960,height:550});
   assert.deepEqual(await p.evaluate(()=>{
    choose(4999);panel38(true);
    const row=slot(4999),area=drawer.getBoundingClientRect(),r=row.getBoundingClientRect();
    const ok=[r.top>=area.top,r.bottom<=area.bottom+1,drawer.scrollWidth<=drawer.clientWidth+1];
    panel38(false);return ok
   }),[true,true,true]);
   await p.setViewportSize({width:1360,height:768});
   if(platform!=='qq'){
    assert.deepEqual(await p.evaluate(()=>{
     const state={on:true,room:'1234',phase:'ok'};
     receive({live:{state}});
     for(let i=0;i<80;i++)liveTest.take({key:'a',by:'测试',text:'未找到 '+i,rows:[]});
     $('liveOpen').click();
     $('wishText9').value='测试歌曲';$('wishChoose9').click();
     const {n}=JSON.parse(sent.findLast(x=>x.startsWith('wish9:')).slice(6));
     receive({wish9:{n,rows:[['12','测试歌曲','一','4:00',false,'','open'],['BV1xx411c7mD','测试歌曲','二','4:00',false,'','open']]}});
     const box=$('liveRows'),first=box.firstElementChild,kept=box.lastElementChild;
     const candidate=document.querySelector('.versions9 button');
     const modes=document.querySelectorAll('.wishSort9 button');
     modes[2].click();modes[1].click();modes[0].click();
     receive({live:{state}});
     const ok=[first===box.firstElementChild,kept===box.lastElementChild,candidate===document.querySelector('.versions9 button'),box.childElementCount];
     first.querySelectorAll('button')[1].click();
     ok.push($('wishChoices9').hidden,liveTest.list.at(-1).state,box.firstElementChild.querySelector('em').textContent,box.lastElementChild===kept);
     return ok
    }),[true,true,true,80,true,'cancel','已取消',true]);
   }
   const paints=await p.evaluate(()=>{
    // Feed the display loop a deterministic 90 Hz clock without queuing real frames.
    const raf=window.requestAnimationFrame;window.requestAnimationFrame=()=>0;
    function run(type){
     const now=performance.now();
     nextFrame36=motion36=trailing10=nextMotion10=0;sent.length=0;
     move23({type});
     for(let i=0;i<25;i++)frame36(now+i*1000/90);
     return sent.filter(x=>x==='paint22').length
    }
    try{return [run('pointerover'),run('click'),run('transitionrun')]}
    finally{window.requestAnimationFrame=raf}
   });
   assert.equal(paints[0],2);assert.equal(paints[1],2);assert.ok(paints[2]>=4&&paints[2]<10);
   assert.deepEqual(errors,[]);
   console.log('PASS '+platform+' deep queue, stable buttons, scroll and mirror requests '+paints.join('/'));
   await p.close()
  }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
