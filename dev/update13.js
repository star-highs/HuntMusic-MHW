// Loaded after keys13.js. Only explicit button presses request GitHub access.
(()=>{
 const panel=$('updates13');
 function add(parent,tag,id,text=''){
  const node=document.createElement(tag);
  node.id=id;node.textContent=text;parent.append(node);return node
 }
 const head=add(panel,'div','versionRow13');
 const current=add(head,'span','current13','当前版本 ');
 add(current,'b','version13','INIT_VERSION13');
 const check=add(head,'button','check13','检查版本');
 const install=add(head,'button','install13','一键更新');
 check.type=install.type='button';
 const status=add(panel,'div','updateStatus13');
 status.setAttribute('role','status');status.setAttribute('aria-atomic','true');
 const bar=add(panel,'progress','download13');
 bar.max=100;bar.setAttribute('aria-label','更新下载进度');
 const busy=new Set(['checking','downloading','verifying','scheduled','recovery']);
 const warning=new Set(['invalid','rollback','recovery','network','error']);
 const success=new Set(['latest','scheduled','installed']);
 function show(data){
  const state=data.state;
  const version=typeof data.version==='string'&&/^v?\d+\.\d+\.\d+(?:-[\w.-]+)?$/.test(data.version)&&data.version.length<=32
   ?' v'+data.version.replace(/^v/,''):'';
  const percent=Number.isFinite(data.percent)?Math.min(100,Math.max(0,Math.floor(data.percent))):0;
  const messages={
   idle:'从 GitHub 获取稳定版，退出游戏后安装，保留个人设置。',
   checking:'正在检查 GitHub 最新稳定版…',
   latest:(version?'最新稳定版'+version+'，':'')+'当前版本无需更新。',
   available:'可更新到'+(version||'最新稳定版')+'，退出游戏后安装。',
   downloading:'正在下载'+version+'　'+percent+'%',
   verifying:'正在校验'+version+' 安装包…',
   scheduled:'已准备好'+version+'。退出游戏后将自动安装，请稍候再启动。',
   installed:'已成功安装'+(version||'新版本')+'，个人设置已保留。',
   rollback:(version?'更新到'+version+' 失败':'安装失败')+'，已恢复原版本。可以重试更新。',
   recovery:'自动回滚失败。请退出游戏，按安装说明从备份恢复。',
   private:'仓库为私有或暂无稳定版。请稍后重试或从发布页下载整包。',
   network:'无法连接 GitHub，请检查网络后重试。',
   limited:'GitHub 暂时限制请求，请稍后再检查。',
   invalid:'版本或文件校验失败，请重新检查版本或手动安装。',
   busy:'已有更新任务在后台运行，请稍后刷新状态。',
   error:'更新失败，请重试或按安装说明手动安装。'
  };
  const mode=typeof state==='string'&&Object.hasOwn(messages,state)?state:'error';
  panel.dataset.state=mode;
  panel.dataset.tone=warning.has(mode)?'warning':success.has(mode)?'success':'normal';
  check.disabled=busy.has(mode);
  check.textContent=mode==='busy'?'刷新状态':'检查版本';
  install.disabled=check.disabled||mode==='busy'||mode==='latest';
  bar.hidden=mode!=='downloading';
  bar.value=percent;
  status.textContent=messages[mode];
  redraw22()
 }
 window.receiveUpdate13=packet=>{
  if(!packet?.update13)return false;
  show(packet.update13);return true
 };
 window.updateMenu13=()=>{
  panel.hidden=false;
  raw('update13:status')
 };
 function request(command){
  if(panel.hidden||!$('prefs13').open||$('prefs13').classList.contains('first13'))return;
  if(command!=='status')show({state:'checking'});
  raw('update13:'+command)
 }
 check.onclick=()=>request(panel.dataset.state==='busy'?'status':'check');
 install.onclick=()=>request('install');
 show({state:'idle'})
})();
