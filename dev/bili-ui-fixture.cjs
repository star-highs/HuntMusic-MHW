// Isolate the compiled player from all requests, including media and covers.
const fs=require('node:fs');
module.exports=async function mockBiliUi(page){
  const errors=[];
  page.setDefaultTimeout(6000);
  page.on('pageerror',e=>errors.push(e.message));
  await page.route('**/*',r=>r.abort());
  await page.evaluate(()=>{
   window.sent=[];window.chrome=window.chrome||{};
   chrome.webview={postMessage:m=>sent.push(m),addEventListener:(t,f)=>window.receive=m=>f({data:m})};
   const media=HTMLMediaElement.prototype;
   media.play=async function(){this.on13=true};media.pause=function(){this.on13=false};media.load=()=>{};
   Object.defineProperties(media,{
    src:{set(v){this.url13=v},get(){return this.url13||''}},paused:{get(){return !this.on13}},
    readyState:{get(){return 4}},duration:{get(){return 300}},
    currentTime:{get(){return this.at13||0},set(t){this.at13=t}}
   })
  });
  await page.setContent(fs.readFileSync(__dirname+'/bin/bi.html','utf8'));
  return errors
};
