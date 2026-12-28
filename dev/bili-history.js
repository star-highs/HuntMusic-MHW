// Only list:history / list:historyMore request viewing history. The cursor and
 // rows stay in this Bilibili page. No watch progress, deletion or write API.
 let history13=null;
 function personal13(kind){
  const laterPage=kind==='later',title=laterPage?'稍后再看':'历史记录';
  const route=laterPage?'list:later':'list:history';
  const owner13=String(me?.uid||'');
  return open(route,async push=>{
   const live=()=>owner13&&login&&me?.uid===owner13;
   const put=page=>{if(live())push({title,owner13,...page})};
   if(!live()){push({title,error:'请先登录哔哩哔哩',owner13});return}
   const more=kind==='historyMore';
   let state;
   try{
    const nav=await get('/x/web-interface/nav');
    if(!live()||!nav?.isLogin||String(nav.mid)!==owner13){
     history13=null;put({error:'账号已变化，请重新登录后刷新'});return
    }
    if(laterPage){
     const d=await get('/x/v2/history/toview');
     if(d?.list===null){put({error:'稍后再看里还没有视频'});return}
     if(!Array.isArray(d?.list))throw fail(-400);
     const rows=unique(d.list.filter(v=>v&&REST.test(v.bvid||'')).map(v=>
      row(v.bvid,v.title||'已失效视频',v.owner?.name,v.duration,v.state<0||!v.title,v.pic,v.videos)));
     put(rows.length?{rows,total:rows.length}:{error:'稍后再看里还没有视频'});return
    }
    if(!more)history13={owner13,rows:[],seen:new Set(),cursors:new Set(),cursor:{},ended:false};
    state=history13;
    if(!state||state.owner13!==owner13){put({error:'请刷新历史记录'});return}
    const page=flags=>put({rows:state.rows.slice(),total:state.rows.length,...flags});
    for(let i=0;i<3&&!state.ended;i++){
     const d=await get('/x/web-interface/history/cursor',{ps:30,type:'archive',...state.cursor});
     if(!live()||history13!==state)return;
     if(d?.list===null){state.ended=true;break}
     if(!Array.isArray(d?.list))throw fail(-400);
     for(const v of d.list){
      const h=v?.history;
      if(!h||h.business!=='archive'||!REST.test(h.bvid||''))continue;
      const n=Number(h.page||1);
      if(!Number.isInteger(n)||n<1||n>9999)continue;
      const id=h.bvid+(n>1?'p'+n:'');
      if(state.seen.has(id))continue;
      state.seen.add(id);
      const label=(v.title||'已失效视频')+(n>1?' · P'+n+(h.part?' '+h.part:''):'');
      state.rows.push(row(id,label,v.author_name,v.duration,!v.title||v.title==='已失效视频'||v.state<0,v.cover,-1));
      if(state.rows.length>=3000){state.ended=true;page({limited:true});return}
     }
     const c=d.cursor,tag=c&&[c.max,c.view_at,c.business].join('/');
     state.ended=!d.list.length||!c||!(+c.view_at>0)||!(+c.max>=0)||state.cursors.has(tag)||
       d.has_more===false||d.list.length<Number(c.ps||30);
     if(!state.ended){
      state.cursors.add(tag);
      state.cursor={max:c.max,view_at:c.view_at,business:c.business||'archive'}
     }
     if(!state.ended&&i<2&&state.rows.length)page({partial23:true})
    }
    if(state.rows.length||!state.ended)page({older13:!state.ended});
    else put({error:'历史记录中还没有可播放的视频'})
   }catch(e){
    if(e.code===-101){history13=null;put({error:why(e)});return}
    if(state?.rows.length&&live())put({rows:state.rows.slice(),older13:true,limited:true,error:why(e)});
    else put({error:why(e)})
   }
  })
 }
