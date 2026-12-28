// The Player exports a local page for each startup service. Exercise the
// actual settings dialog with a simulated host and no external requests.
const {chromium}=require('playwright'),fs=require('node:fs'),assert=require('node:assert/strict');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const [service,width,height] of [['ne',960,540],['bi',1280,720],['qq',2121,909]]){
   const page=await browser.newPage({viewport:{width,height}}),errors=[];
   page.setDefaultTimeout(3500);
   page.on('pageerror',e=>errors.push(e.message));
   await page.route('**/*',r=>r.abort());
   await page.evaluate(()=>{
    window.sent=[];window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:s=>sent.push(s),addEventListener:(_,fn)=>window.receive=m=>fn({data:m})}
   });
   await page.setContent(fs.readFileSync(service+'.html','utf8'));
   const signals=()=>page.evaluate(()=>sent.filter(s=>s.startsWith('update13:')));
   const send=(state,version='',percent=0)=>page.evaluate(update13=>receive({update13}),{state,version,percent});
   const text=()=>page.innerText('#updateStatus13');
   const check=page.locator('#check13'),install=page.locator('#install13');
   const layout=async label=>{
    const valid=await page.evaluate(()=>{
     const box=$('prefs13');
     return box.scrollWidth<=box.clientWidth+1&&box.scrollHeight<=box.clientHeight+1&&
      ['prefTitle13','bind130','bind134','check13','install13','updateStatus13','save13'].every(id=>{
       const r=$(id).getBoundingClientRect();
       return r.width>0&&r.height>0&&r.left>=0&&r.right<=innerWidth&&r.top>=0&&r.bottom<=innerHeight
      })
    });
    assert.ok(valid,service+' settings overflow during '+label)
   };
   await page.evaluate(()=>{
    const defaults=['Home','Ctrl+Alt+Left','Ctrl+Alt+Right','Ctrl+Alt+Up','Ctrl+Alt+Down'];
    window.keys=first=>receive({keys13:{defaults,values:defaults,first,saved:!first,problem:''}});
    keys(true)
   });
   assert.equal(await page.isVisible('#updates13'),false);
   assert.deepEqual(await signals(),[]);
   await page.click('#save13');await page.evaluate(()=>keys(false));await page.click('#settings13');
   assert.deepEqual(await signals(),['update13:status']);
   assert.match(await page.innerText('#version13'),/^\d+\.\d+\.\d+([+-][\w.-]+)?$/);
   assert.equal(await check.innerText(),'检查版本');assert.equal(await install.innerText(),'一键更新');
   await layout('idle');
   await install.click();
   await page.evaluate(()=>{$('check13').click();$('install13').click()});
   assert.deepEqual(await signals(),['update13:status','update13:install']);
   await send('checking');assert.ok(await install.isDisabled()&&await check.isDisabled());
   await send('downloading','1.4.1',42.3);
   assert.match(await text(),/1\.4\.1.*42%/);
   assert.equal(await page.locator('#download13').evaluate(p=>p.value),42);
   assert.ok(await page.isVisible('#download13'));
   await layout('downloading');
   await page.screenshot({path:service+'-update13.png',animations:'disabled'});
   await page.click('#cancel13');
   await send('downloading','1.4.1',105);
   assert.equal(await page.locator('#download13').evaluate(p=>p.value),100);
   await page.click('#settings13');
   assert.deepEqual(await signals(),['update13:status','update13:install','update13:status']);
   assert.ok(await install.isDisabled());
   await send('verifying','1.4.1');
   assert.equal(await page.isVisible('#download13'),false);assert.match(await text(),/校验/);
   await send('scheduled','1.4.1');
   assert.match(await text(),/退出游戏后/);assert.ok(await install.isDisabled());
   await layout('scheduled');
   await send('installed','1.4.1');assert.match(await text(),/已成功/);
   await check.click();assert.equal((await signals()).at(-1),'update13:check');
   await send('available','v1.4.2');assert.match(await text(),/到 v1\.4\.2/);
   assert.ok(await install.isEnabled());
   await send('latest','1.3.9');assert.match(await text(),/稳定版 v1\.3\.9.*无需更新/);
   assert.ok(await install.isDisabled()&&await check.isEnabled());
   await send('busy');assert.ok(await install.isDisabled());await check.click();
   assert.equal((await signals()).at(-1),'update13:status');
   for(const [state,pattern] of Object.entries({
    private:/私有/,network:/网络/,limited:/限制请求/,invalid:/校验失败/,error:/更新失败/,rollback:/已恢复原版本/,recovery:/备份恢复/
   })){
    await send(state,'1.4.2');assert.match(await text(),pattern);
    await layout(state);assert.equal(await install.isDisabled(),state==='recovery')
   }
   await send('available','<img src=x onerror=alert(1)>');
   assert.equal(await page.locator('#updates13 img').count(),0);
   await send('__proto__');assert.match(await text(),/更新失败/);
   await send('private');
   await page.click('#bind132');await page.keyboard.press('Control+Alt+ArrowLeft');await page.click('#save13');
   assert.match(await page.innerText('#warn13'),/重复/);
   await layout('shortcut warning');
   await page.click('#defaults13');await page.click('#save13');
   assert.equal((await signals()).length,5);
   assert.deepEqual(errors,[]);
   console.log('PASS',service,width,height,'local status only, check/install, progress, reopen, errors and recovery');
   await page.close()
  }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
