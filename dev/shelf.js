// The cloud service owns the card labels. Keep unlabelled fallback cards reachable.
const shelf10=(()=>{
 const view=document.querySelector('main'),grid=$('grid'),bar=$('heading').parentElement;
 const tabs=document.createElement('div');
 tabs.id='shelf10';tabs.hidden=true;tabs.setAttribute('role','group');tabs.setAttribute('aria-label','歌单分类');
 $('heading').after(tabs);
 const buttons=['我创建的','我收藏的','未分类'].map((label,i)=>{
  const b=document.createElement('button');
  b.type='button';b.append(label,document.createElement('span'));
  b.setAttribute('aria-controls','grid');b.onclick=()=>select(i);tabs.append(b);
  return b
 });
 const cloud=()=>!QQ&&!document.body.classList.contains('bili');
 let owner,preferred=0,scroll=[0,0,0],groups,selected=-1,columns=0,pitch=0,frame=0;
 const items=()=>groups[selected];
 function card(index){
  const [id,title,url,,total]=items()[index];
  const b=document.createElement('button');
  b.type='button';b.className='card';b.dataset.tile=index;
  b.style.setProperty('--h',220+index*40);
  b.innerHTML='<div class="art"><b aria-hidden="true">▶</b></div><span></span><small></small>';
  b.children[1].textContent=b.title=title;
  b.lastElementChild.textContent=Number.isFinite(total)?total+' 首':'';
  let cover=url;
  if(url)try{
   const u=new URL(url);
   if(/^https?:$/.test(u.protocol)&&u.hostname.endsWith('.music.126.net')){
    u.searchParams.set('param','320y320');cover=u.href
   }
  }catch{}
  pic(b.firstChild,cover);b.onclick=()=>send('list:'+id);
  return b
 }
 // The full height keeps the scrollbar stable. Never force a column number
 // on a tile, since that would keep obsolete columns alive after a resize.
 function draw(){
  if(!groups||!pitch)return;
  const top=view.getBoundingClientRect().top-grid.getBoundingClientRect().top;
  const start=Math.min(items().length,Math.max(0,Math.floor(top/pitch)-1)*columns);
  const stop=Math.max(start,Math.min(items().length,(Math.ceil((top+view.clientHeight)/pitch)+1)*columns));
  bar.classList.toggle('pinned10',top>=-bar.offsetHeight-12);
  const offset=start/columns*pitch+'px';
  if(grid.style.paddingTop!==offset)grid.style.paddingTop=offset;
  while(grid.firstChild&&+grid.firstChild.dataset.tile<start)grid.firstChild.remove();
  while(grid.lastChild&&+grid.lastChild.dataset.tile>=stop)grid.lastChild.remove();
  const first=grid.firstChild?+grid.firstChild.dataset.tile:stop;
  const before=document.createDocumentFragment(),after=document.createDocumentFragment();
  for(let i=start;i<first;i++)before.append(card(i));
  for(let i=grid.lastChild?+grid.lastChild.dataset.tile+1:stop;i<stop;i++)after.append(card(i));
  if(before.childNodes.length)grid.prepend(before);
  if(after.childNodes.length)grid.append(after)
 }
 function schedule(){
  if(groups&&!frame)frame=requestAnimationFrame(()=>{frame=0;draw()})
 }
 function layout(y){
  if(!groups||!grid.clientWidth)return;
  const style=getComputedStyle(grid),sizes=style.gridTemplateColumns.split(' ');
  const height=Math.ceil(parseFloat(sizes[0]))+68;
  if(!Number.isFinite(height))return;
  const gap=parseFloat(style.rowGap);
  const changed=sizes.length!==columns||pitch!==height+gap;
  if(changed&&y===undefined&&pitch){
   const top=view.getBoundingClientRect().top-grid.getBoundingClientRect().top;
   const next=height+gap;
   if(sizes.length===columns&&Math.abs(next-pitch)<=2){
    // WebView2 inserts a scrollbar after the initial height is set. Its
    // width can change the tile height by one pixel at fractional zoom.
    y=view.scrollTop
   }else if(top>0){
    const row=Math.floor(top/pitch),fraction=top/pitch-row;
    y=view.scrollTop-top+(Math.floor(row*columns/sizes.length)+fraction)*next
   }
  }
  // Old padding can exceed the entire new height when widening a scrolled grid.
  if(changed||y!==undefined)grid.style.paddingTop='';
  columns=sizes.length;
  pitch=height+gap;
  grid.style.gridAutoRows=height+'px';
  grid.style.height=Math.ceil(items().length/columns)*pitch-gap+'px';
  if(y!==undefined)view.scrollTop=y;
  draw()
 }
 const resize=new ResizeObserver(()=>layout());
 function select(i){
  if(!groups||!groups[i].length||i===selected)return;
  scroll[selected]=view.scrollTop;preferred=i;selected=i;grid.replaceChildren();
  buttons.forEach((b,k)=>b.setAttribute('aria-pressed',k===selected));
  layout(scroll[i]);redraw22()
 }
 function open(cards){
  if(owner!==account){owner=account;preferred=0;scroll=[0,0,0]}
  groups=[[],[],[]];
  for(const t of cards)groups[t[3]==='创建'?0:t[3]==='收藏'?1:2].push(t);
  selected=groups[preferred].length?preferred:groups.findIndex(g=>g.length);
  tabs.hidden=false;bar.classList.add('hasShelf10');
  buttons.forEach((b,i)=>{
   const n=groups[i].length;
   b.hidden=i===2&&!n;b.disabled=!n;b.setAttribute('aria-pressed',i===selected);
   b.lastChild.textContent=n
  });
  layout(scroll[selected]);resize.observe(view);resize.observe(grid);
  view.addEventListener('scroll',schedule,{passive:true})
 }
 function leave(){
  if(!groups)return;
  scroll[selected]=view.scrollTop;groups=null;pitch=columns=0;
  grid.style.gridAutoRows=grid.style.height=grid.style.paddingTop='';
  tabs.hidden=true;bar.classList.remove('hasShelf10','pinned10');
  resize.disconnect();view.removeEventListener('scroll',schedule);
  cancelAnimationFrame(frame);frame=0
 }
 return {cloud,open,leave,get active(){return !!groups&&owner===account&&cloud()}}
})();
