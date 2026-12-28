(()=>{
 const actions=['打开 / 收起菜单','上一首','下一首','提高音量','降低音量'];
 const box=document.createElement('dialog');
 box.id='prefs13';box.setAttribute('aria-labelledby','prefTitle13');
 box.innerHTML=`
 <h2 id="prefTitle13">快捷键与更新</h2>
 <p id="help13">点选右侧按键，再按新组合。按 Esc 取消录入。</p>
 <div id="pairs13"></div>
 <p id="keyInfo13">可用字母、方向键、功能键和 Ctrl、Alt、Shift。客户端模式下由客户端控制切歌和音量。</p>
 <div id="updates13" hidden></div>
 <div id="warn13" role="status"></div>
 <div class="actions13"><button id="defaults13">恢复默认</button><span></span><button id="cancel13">取消</button><button id="save13">保存</button></div>`;
 document.body.append(box);
 const buttons=actions.map((name,i)=>{
  const row=document.createElement('div'),b=document.createElement('button');
  row.textContent=name;b.type='button';b.id='bind13'+i;
  b.setAttribute('aria-label',name);b.onclick=()=>edit(i);
  row.append(b);$('pairs13').append(row);return b
 });
 let current,values=[],capture=-1,first=false;
 const paint=()=>{buttons.forEach((b,i)=>{
  b.textContent=capture===i?'按下新快捷键…':values[i]?.replaceAll('+',' + ');
  b.classList.toggle('capturing13',capture===i)
 });redraw22()};
 function edit(i){capture=i;put('warn13','');paint()}
 function close(){
  capture=-1;box.close();raw('keys:close');redraw22()
 }
 function open(){
  first=current.first;
  values=current.values.slice();capture=-1;
  put('prefTitle13',first?'选择菜单快捷键':'快捷键与更新');
  put('help13',first?'直接保存即可使用默认键。没有 Home 键？点击下方按键，再按 Ctrl + M。':'点击按键可重新录入，按 Esc 取消录入。设置保存在 Hotkeys.ini。');
  put('save13',first?'保存并开始使用':'保存');
  $('cancel13').hidden=first;
  box.classList.toggle('first13',first);
  put('warn13',current.problem);paint();
  if(!box.open)box.showModal();
  $('save13').focus();
  raw('keys:open');
  if(!first)window.updateMenu13?.()
 }
 $('settings13').onclick=()=>{if(current)open();else raw('keys:init')};
 window.receiveSettings13=s=>{
  const data=s?.keys13;
  if(!data)return false;
  current=data;
  const label=data.values[0].replaceAll('+',' + ');
  put('keyHint13',label+'　收起');
  $('settings13').title='设置与更新 · 菜单键 '+label;
  if(data.saved&&box.open)close();
  else if(!box.open&&data.first)open();
  else if(box.open&&data.problem)put('warn13',data.problem);
  return true
 };
 $('cancel13').onclick=close;
 $('defaults13').onclick=()=>{values=current.defaults.slice();edit(-1)};
 $('save13').onclick=()=>{
  edit(-1);
  if(new Set(values.map(v=>v.toUpperCase())).size!==5){put('warn13','快捷键重复，请为每个操作选择不同的按键');return}
  raw('keys:save:'+values.join('|'))
 };
 box.oncancel=e=>{e.preventDefault();if(capture>=0)edit(-1);else if(!first)close()};
 function key(code){
  const aliases={Backspace:'Back',ScrollLock:'Scroll',NumpadAdd:'Add',NumpadSubtract:'Subtract',NumpadMultiply:'Multiply',NumpadDivide:'Divide',NumpadDecimal:'Decimal'};
  if(aliases[code])return aliases[code];
  if(/^(Key[A-Z]|Digit[0-9]|Arrow(Up|Down|Left|Right)|F([1-9]|1\d|2[0-4])|Numpad\d|Home|End|PageUp|PageDown|Insert|Delete|Space|Pause|NumLock|Comma|Period|Backquote|Minus|Equal|BracketLeft|BracketRight)$/.test(code))
   return code.replace(/^(Key|Digit|Arrow)/,'').replace('Numpad','NumPad')
 }
 window.addEventListener('keydown',e=>{
  if(!box.open||capture<0)return;
  if(e.code==='F8'){put('warn13','F8 留给游戏观赏模式，请选择其他按键');return}
  e.preventDefault();e.stopImmediatePropagation();
  if(e.repeat||e.isComposing||/^(Control|Shift|Alt)(Left|Right)$/.test(e.code))return;
  if(e.code==='Escape'){edit(-1);return}
  const k=key(e.code),value=(e.ctrlKey?'Ctrl+':'')+(e.altKey?'Alt+':'')+(e.shiftKey?'Shift+':'')+k;
  if(e.metaKey||!k||/^(Ctrl\+Alt\+(H|Comma|Period|Delete)|.*Alt\+(Shift\+)?F4)$/.test(value)){
    put('warn13','该按键已保留或不支持，请换一个');return
  }
  values[capture]=value;edit(-1)
 },true);
 window.addEventListener('blur',()=>{if(capture>=0)edit(-1)});
 const isText=t=>t?.matches?.('input:not([type=range]):not([type=checkbox]),textarea,[contenteditable=true]');
 document.addEventListener('focusin',e=>{if(isText(e.target))raw('keys:typing')});
 document.addEventListener('focusout',e=>{if(isText(e.target))raw('keys:end')});
})();
