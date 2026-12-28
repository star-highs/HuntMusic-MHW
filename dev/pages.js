// A single observer per render. One DOM batch per task, including after a very tall first paint.
let cancelPages5=()=>{};
function pages5(p,more,pending){
 const root=document.querySelector('main'),target=$('more');
 let closed=false,task=0,observer,failed=false;
 const near=()=>target.getBoundingClientRect().top<=root.getBoundingClientRect().bottom+root.clientHeight;
 function schedule(){
  if(closed||failed||task||!pending())return;
  task=setTimeout(()=>{task=0;if(!closed&&activePage===p&&pending()&&near())append()},30)
 }
 function append(){
  if(closed||activePage!==p||!pending())return;
  failed=false;put('more','加载更多歌曲');
  try{more();schedule()}catch{failed=true;target.hidden=false;put('more','重新加载')}
 }
 cancelPages5=()=>{
  closed=true;clearTimeout(task);observer?.disconnect();
  root.removeEventListener('scroll',schedule);window.removeEventListener('resize',schedule)
 };
 target.onclick=append;
 if(!pending())return;
 if(window.IntersectionObserver){
  observer=new IntersectionObserver(items=>{if(items.some(x=>x.isIntersecting))schedule()},{root,rootMargin:'0px 0px '+root.clientHeight+'px 0px'});
  observer.observe(target)
 }
 root.addEventListener('scroll',schedule,{passive:true});window.addEventListener('resize',schedule);
 schedule()
}
