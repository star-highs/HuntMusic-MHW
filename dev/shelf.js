// Cloud playlists are grouped locally. Each Bilibili tab has its own route,
 // so a user with hundreds of followed collections can open either immediately.
const shelf10=(()=>{
 const view=document.querySelector('main'),grid=$('grid'),bar=$('heading').parentElement;
 const tabs=document.createElement('div');
 tabs.id='shelf10';tabs.hidden=true;tabs.setAttribute('role','group');tabs.setAttribute('aria-label','歌单分类');
 $('heading').after(tabs);
 const cloudLabels=['我创建的','我收藏的','未分类'],biliLabels=['我创建的','我追的合集/收藏夹'];
 const biliRoutes=['mine','list:followed'];
 const biliPage=x=>BILI&&biliRoutes.includes(x);
 let browsingBili=false,biliOwner,biliScroll=[0,0];
 const buttons=cloudLabels.map((label,i)=>{
  const b=document.createElement('button');
  b.type='button';b.append(label,document.createElement('span'));
  b.setAttribute('aria-controls','grid');b.onclick=()=>select(i);tabs.append(b);
  return b
 });
 const filter=document.createElement('input');
 filter.id='biliFilter143';filter.type='search';filter.hidden=true;
 filter.placeholder='筛选标题或 UP 主';filter.maxLength=100;filter.autocomplete='off';
 filter.setAttribute('aria-label','筛选已追踪的合集、收藏夹标题或 UP 主');
 filter.setAttribute('aria-controls','grid');tabs.after(filter);
 const cloud=()=>!QQ&&!document.body.classList.contains('bili');
 let owner,preferred=0,scroll=[0,0,0],groups,selected=-1,columns=0,pitch=0,frame=0;
 const items=()=>groups[selected];
 function card(index){
  const [id,title,url,kind,total,by]=items()[index];
  const b=document.createElement('button');
  b.type='button';b.className='card';b.dataset.tile=index;
  b.style.setProperty('--h',220+index*40);
  b.innerHTML='<div class="art"><b aria-hidden="true">▶</b></div><span></span><small></small>';
  b.children[1].textContent=b.title=title;
  if(browsingBili){
   const label=Number.isFinite(total)?total+' 个视频':'';
   if(selected===1){
    b.firstChild.dataset.kind=kind;
    b.title=[title,kind,by,label].filter(Boolean).join(' · ');
    b.setAttribute('aria-label',b.title)
   }
   const meta=b.lastElementChild;
   if(selected===1&&by){
    const author=document.createElement('em');author.textContent=by;
    meta.append(author)
   }
   meta.append(label)
  }else b.lastElementChild.textContent=Number.isFinite(total)?total+' 首':'';
  let cover=url;
  if(!browsingBili&&url)try{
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
  if(!groups||!items().length||!grid.clientWidth)return;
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
  if(!groups||i===selected)return;
  if(browsingBili){
   if(biliRoutes[i])navigate(biliRoutes[i],false);
   return
  }
  if(!groups[i].length)return;
  scroll[selected]=view.scrollTop;preferred=i;selected=i;grid.replaceChildren();
  buttons.forEach((b,k)=>b.setAttribute('aria-pressed',k===selected));
  layout(scroll[i]);redraw22()
 }
 const normalized=s=>s.normalize('NFKC').toLowerCase().trim();
 function filterCards(p){
  const q=selected===1?normalized(filter.value):'';
  groups[selected]=q?p.cards.filter(t=>normalized(t[1]+' '+(t[5]||'')).includes(q)):p.cards;
  if(p.error)return;
  const n=p.cards.length,visible=items().length;
  const messages=[];
  if(q)messages.push(visible?'找到 '+visible+' 项':'没有匹配的合集或收藏夹');
  if(p.limited)messages.push((p.reason143||'未能读取完整列表')+'，已保留 '+n+' 项，点击刷新重试。');
  else if(p.partial23)messages.push('已加载 '+n+' 项，正在加载更多…');
  else if(!q&&!n)messages.push(selected?'还没有可查看的合集或收藏夹':'还没有创建收藏夹');
  if(p.skipped143&&!p.partial23)messages.push('已跳过 '+p.skipped143+' 个失效或不支持的项目');
  put('state',messages.join('　'))
 }
 filter.oninput=()=>{
  if(!groups||!browsingBili||selected!==1||activePage?.route!==biliRoutes[1])return;
  filterCards(activePage);grid.replaceChildren();
  pitch=columns=biliScroll[1]=0;view.scrollTop=0;
  grid.style.gridAutoRows=grid.style.height=grid.style.paddingTop='';
  bar.classList.remove('pinned10');layout(0);redraw22()
 };
 const countFor=p=>!p||p.error?'':p.cards.length+(p.partial23||p.limited?'+':'');
 function backgroundCount(p){
  if(groups&&browsingBili&&BILI&&biliOwner===p.owner13&&p.route!==route){
   const i=biliRoutes.indexOf(p.route);
   if(i>=0)buttons[i].lastChild.textContent=countFor(p)
  }
 }
 function open(p){
  browsingBili=biliPage(p.route);
  const labels=browsingBili?biliLabels:cloudLabels;
  groups=[[],[],[]];
  if(browsingBili){
   if(biliOwner!==account){biliOwner=account;biliScroll=[0,0];filter.value=''}
   selected=biliRoutes.indexOf(p.route);
   // Counts refer to cards users can actually open, independent of the filter.
   filter.hidden=selected!==1;filterCards(p)
  }else{
   if(owner!==account){owner=account;preferred=0;scroll=[0,0,0]}
   for(const t of p.cards)groups[t[3]==='创建'?0:t[3]==='收藏'?1:2].push(t);
   selected=groups[preferred].length?preferred:groups.findIndex(g=>g.length)
  }
  tabs.setAttribute('aria-label',browsingBili?'收藏分类':'歌单分类');
  tabs.hidden=false;bar.classList.add('hasShelf10');
  buttons.forEach((b,i)=>{
   const n=groups[i].length;
   b.firstChild.textContent=labels[i]||'';
   b.hidden=i>=labels.length||i===2&&!n;b.disabled=!browsingBili&&!n;
   b.setAttribute('aria-pressed',i===selected);
   const source=browsingBili?(i===selected?p:cache.get(biliRoutes[i])):null;
   b.lastChild.textContent=browsingBili?countFor(source):n
  });
  layout((browsingBili?biliScroll:scroll)[selected]);resize.observe(view);resize.observe(grid);
  view.addEventListener('scroll',schedule,{passive:true})
 }
 function leave(keepFilter=false){
  if(!keepFilter)filter.hidden=true;
  if(!groups)return;
  if(items().length)(browsingBili?biliScroll:scroll)[selected]=view.scrollTop;
  groups=null;pitch=columns=0;
  grid.style.gridAutoRows=grid.style.height=grid.style.paddingTop='';
  tabs.hidden=true;bar.classList.remove('hasShelf10','pinned10');
  resize.disconnect();view.removeEventListener('scroll',schedule);
  cancelAnimationFrame(frame);frame=0
 }
 return {cloud,biliPage,backgroundCount,open,leave,get active(){return !!groups&&(browsingBili?BILI&&biliOwner===account:owner===account&&cloud())}}
})();
