// Keep the drawer positioned over the requested row even on the first paint.
// A button captures its queue index. Never reuse it after that slot changes.
function drawRows38(list,anchor){
 const height=list.clientHeight;
 const at=Math.min(anchor??list.scrollTop,Math.max(0,queue.length*62-height));
 const start=Math.max(0,Math.floor(at/62)-6);
 const end=Math.min(queue.length,start+Math.ceil(height/62)+20);
 const scope=QQ?'qq':document.body.classList.contains('bili')?'bi':'ne';
 if(!list.childElementCount)list.append(document.createElement('div'),document.createElement('div'));
 const before=list.firstElementChild,after=list.lastElementChild;
 let row=before.nextElementSibling;
 function drop(){
  const removed=row;
  row=row.nextElementSibling;
  removed.remove()
 }
 while(row!==after&&+row.dataset.pos<start)drop();
 for(let i=start;i<end;i++){
  const song=queue[i],current=i===index;
  const caption=window.queueCaption9?.(song)??song[2];
  if(row!==after&&+row.dataset.pos===i){
   // The same video can acquire a title, picture or unplayable flag in place.
   const prev=row.item38;
   if(prev.song===song&&prev.scope===scope&&prev.id===song[0]&&prev.title===song[1]&&
      prev.art===song[5]&&prev.off===song[4]&&prev.caption===caption&&prev.owner===owner38){
    if(prev.current!==current){
     prev.current=current;
     row.classList.toggle('active38',current);
     row.firstElementChild.children[1].textContent=(current?'▶　':'')+song[1];
     row.lastElementChild.lastElementChild.disabled=current
    }
    row=row.nextElementSibling;
    continue
   }
   drop()
  }
  const item=document.createElement('div');
  item.item38={song,scope,current,id:song[0],title:song[1],art:song[5],off:song[4],caption,owner:owner38};
  item.className='item38';item.dataset.pos=i;
  item.classList.toggle('active38',current);
  const open=action38(item,'',song[1],()=>play38(i));open.disabled=!idOK(song);
  open.innerHTML='<i></i><span></span><small></small>';
  thumb38(open.firstChild,song);
  open.children[1].textContent=(current?'▶　':'')+song[1];
  open.lastChild.textContent=caption;buttons38(item,song,i);
  list.insertBefore(item,row)
 }
 while(row!==after)drop();
 before.style.height=start*62+'px';
 after.style.height=(queue.length-end)*62+'px';
 if(anchor!=null)list.scrollTop=at
}

// Repeating live-state packets must not detach a button between press and release.
function historyRows10(box,recent,create){
 const rows=box.rows10??=new WeakMap();
 let cursor=box.firstChild;
 for(const x of recent){
  let cached=rows.get(x);
  if(!cached||cached.state!==x.state||cached.title!==x.title||cached.note!==x.note||cached.source!==x.source){
   if(cached?.node===cursor)cursor=cursor.nextSibling;
   cached?.node.remove();
   cached={node:create(x),state:x.state,title:x.title,note:x.note,source:x.source};
   rows.set(x,cached)
  }
  if(cursor===cached.node)cursor=cursor.nextSibling;
  else box.insertBefore(cached.node,cursor)
 }
 while(cursor){
  const old=cursor;
  cursor=cursor.nextSibling;
  old.remove()
 }
}
