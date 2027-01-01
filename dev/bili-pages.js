// Personal lists are owned by the signed-in Bilibili account. A host-side
// transport error may have no owner, but must never carry any rows or cards.
function biTitle13(x){
 return x==='list:history'?'历史记录':x==='list:later'?'稍后再看':''
}
// Remember the final directory while a card is already open. Returning
// should neither discard the later pages nor fetch the whole directory again.
function rememberFavorites143(p,key,pages,times){
 if(key!=='bi'||!pages||!['mine','list:followed'].includes(p.route)||p.error)return false;
 if((p.partial23||p.limited)&&pages.get(p.route)?.cards?.length>p.cards.length)return true;
 pages.set(p.route,p);shelf10.backgroundCount(p);
 if(p.partial23)times.delete(p.route);else times.set(p.route,Date.now());
 while(pages.size>24)pages.delete(pages.keys().next().value);
 return true
}
function ownsPage13(p,key,uid){
 const favorite=p.route==='list:followed'||/^list:[sf]\d+$/.test(p.route);
 if(!favorite&&!biTitle13(p.route)&&!(key==='bi'&&(p.route==='mine'||p.owner13)))return true;
 if(key!=='bi')return false;
 if(!p.owner13)return !!p.error&&!p.rows.length&&!p.cards.length;
 return !!uid&&String(uid)===p.owner13
}
function closeHistory13(){
 if(!BILI||route!=='list:history')return;
 clearTimeout(requestTimer);
 // Do not restore a private view when the panel or library reopens. The
 // current song and the queue created by explicitly playing a row survive.
 route=history8.pop()||'mine';
 render(cache.get(route)||{route,rows:[],cards:[],error:'点击刷新加载内容'})
}
function older13(){
 const b=$('older13');
 if(!BILI||route!=='list:history'||!activePage?.older13||b.disabled||b.hidden)return;
 b.disabled=true;b.textContent='正在加载…';
 raw('list:historyMore')
}
function personalState13(p){
 const b=$('older13');
 b.hidden=!(BILI&&route==='list:history'&&p.older13&&!p.partial23);
 b.disabled=false;b.textContent='加载更早';
 if(!BILI||!biTitle13(route)||p.error||p.partial23)return;
 if(!p.rows.length)put('state',route==='list:history'?'暂无可播放的历史记录':'稍后再看里还没有视频');
 else if(p.limited)put('state','已显示最近的 '+p.rows.length+' 个视频')
}
