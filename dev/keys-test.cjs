const {chromium}=require('playwright'),fs=require('fs'),assert=require('node:assert/strict');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
 for(const [width,height,platform] of [[960,540,'ne'],[1280,720,'bi'],[2121,909,'qq']]){
  const page=await browser.newPage({viewport:{width,height}});
  page.setDefaultTimeout(3200);
  const errors=[];page.on('pageerror',e=>errors.push(e.message));
  await page.route('**/*',r=>r.abort());
  await page.evaluate(()=>{
   window.msgs=[];window.chrome=window.chrome||{};
   window.chrome.webview={postMessage:s=>msgs.push(s),addEventListener:(_,f)=>window.reply=data=>f({data})}
  });
  await page.setContent(fs.readFileSync(platform+'.html','utf8'));
  const defaults=['Home','Ctrl+Alt+Left','Ctrl+Alt+Right','Ctrl+Alt+Up','Ctrl+Alt+Down'];
  const post=async data=>page.evaluate(keys13=>reply({keys13}),{defaults,values:defaults,...data});
  await post({first:true});
  assert.equal(await page.isVisible('#prefs13'),true);
  assert.equal(await page.isVisible('#bind131'),false);
  await page.screenshot({path:platform+'-guide13.png'});
  if(platform!=='ne'){
   await page.click('#bind130');await page.keyboard.press('Control+m');
  }
  await page.click('#save13');
  const values=defaults.slice();if(platform!=='ne')values[0]='Ctrl+M';
  assert.equal(await page.evaluate(()=>msgs.find(x=>x.startsWith('keys:save:'))),'keys:save:'+values.join('|'));
  await post({first:false,values,saved:true});
  assert.equal(await page.isVisible('#prefs13'),false);
  assert.equal(await page.innerText('#keyHint13'),values[0].replaceAll('+',' + ')+'　收起');
  await page.click('#settings13');await page.click('#bind132');
  for(const key of ['F8','Shift+F8']){
   await page.keyboard.press(key);
   assert.match(await page.innerText('#warn13'),/观赏模式/);
   assert.match(await page.innerText('#bind132'),/按下新/);
  }
  await page.keyboard.press('Control+Alt+h');
  assert.match(await page.innerText('#warn13'),/保留/);
  await page.keyboard.press('Control+Alt+ArrowLeft');await page.click('#save13');
  assert.match(await page.innerText('#warn13'),/重复/);
  await page.click('#defaults13');await page.click('#bind132');await page.keyboard.press('F9');
  await page.screenshot({path:platform+'-settings13.png'});
  await page.click('#save13');
  assert.equal(await page.evaluate(()=>msgs.filter(x=>x.startsWith('keys:save:')).at(-1).split('|')[2]),'F9');
  assert.deepEqual(errors,[]);
  console.log('PASS',width,height,platform,'first choice, settings, modifiers, conflict, defaults');
  await page.close()
 }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
