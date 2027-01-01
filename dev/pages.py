# Keep coop8's whole40/find40 fetchers, virtual list40, Bili part handling
# and leader share wrapper. A queue can grow independently of its page.
ui=sub(ui,"priority38=[];queue=rows.slice();","priority38=[];pagePrefix8=rows.map(t=>t[0]);queue=rows.slice();")
a=ui.index('function extend32(p){')
b=ui.index('function discardNext()',a)
ui=ui[:a]+"""let pagePrefix8=[];
function extend32(p){
 if(!queue.length||!queueRoute||p.route!==queueRoute||p.rows.length<=pagePrefix8.length||
    !pagePrefix8.every((id,i)=>p.rows[i][0]===id))return;
 const start=queue.length,ids=new Set(queue.map(t=>t[0]));
 for(const t of p.rows.slice(pagePrefix8.length)){
  pagePrefix8.push(t[0]);
  if(!ids.has(t[0])){ids.add(t[0]);queue.push(t)}
 }
 if(queue.length!==start){add32(start);mark();prepareNext()}
}
"""+ui[b:]
# Playing a priority item reorders the queue, not the source page.
ui=sub(ui,"queueRoute='';return index+1","return index+1")
# Removing an already-played request must not detach an expanding playlist.
coop=sub(coop,'if(i>=0&&i!==index&&!ahead.has(x.id))remove38(i)',
         'if(i>=0&&i!==index&&!ahead.has(x.id)){const r=queueRoute;remove38(i);queueRoute=r}')
coop=sub(coop,'if(k>=0&&k!==index)remove38(k)',
         'if(k>=0&&k!==index){const r=queueRoute;remove38(k);queueRoute=r}')

# Cloud playlists are grouped from their server-provided ownership labels.
# The existing cache is scoped to the library/account and invalidated on a heart edit.
ui=sub(ui,'</style><body',read(dev/'shelf.css')+'\n</style><body')
ui=sub(ui,'function cards(items){',read(dev/'shelf.js')+'\nfunction cards(items){')
ui=sub(ui,'x=route;cache.delete(route);catalogAt.delete(route)',
          'x=route;if(!shelf10.active)cache.delete(route);catalogAt.delete(route)')
ui=sub(ui,"route=x;if(!QQ&&(x==='daily'||x==='mine'))cache.delete(x);",
          "route=x;const mine10=x==='mine'&&shelf10.cloud()||shelf10.biliPage(x);if(!QQ&&!mine10&&(x==='daily'||x==='mine'))cache.delete(x);")
ui=sub(ui," render(cached||{route,rows:found,", """ if(mine10&&shelf10.active&&cached&&cached===activePage){
  if(Date.now()-(catalogAt.get(x)||0)>=45000)put('state',BILI?'正在刷新收藏…':'正在刷新歌单…')
 }else render(cached||{route,rows:found,""")
ui=sub(ui,"if((QQ||x.startsWith('list:'))&&cached", "if((mine10||QQ||x.startsWith('list:'))&&cached")
ui=sub(ui," const preserve=activePage?.route===p.route", """ const grouped10=p.route==='mine'&&p.cards.length&&shelf10.cloud()||shelf10.biliPage(p.route);
 shelf10.leave(BILI&&p.route==='list:followed');
 const preserve=!grouped10&&activePage?.route===p.route""")
ui=sub(ui,"$('grid').replaceChildren();cards(p.cards);", "$('grid').replaceChildren();if(!grouped10)cards(p.cards);")
ui=sub(ui,"$('more').hidden=true;list40(true);", """$('more').hidden=true;list40(true);
 if(grouped10){
  if(!BILI&&p.partial23)put('state','已加载 '+p.cards.length+' 个歌单'+(p.limited?'，其余歌单载入失败，点击刷新重试。':'，正在加载其余歌单…'));
  shelf10.open(p)
 }
 """)
# When refreshing a complete cache, keep showing that list until a fresh complete result arrives.
ui=sub(ui,"if(p.error&&cache.has(route))", """if(shelf10.active&&(p.partial23||BILI&&p.limited)&&cache.get(route)?.cards?.length>p.cards.length){
  if(p.limited)put('state',(BILI?'收藏':'歌单')+'更新未完成，已保留上次结果。点击刷新重试。');
  return
 }
 if(p.error&&cache.has(route))""")
