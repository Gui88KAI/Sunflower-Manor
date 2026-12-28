// 对着真的在跑的桌宠叫一声：node 叫一声.js [x y]。x y 是输入框上方那一条上的一点（屏幕坐标），给了就在真窗口上演一整遍：拔出来，过 1.6 秒再叫剑回去
const fs=require('fs'),h=process.env.USERPROFILE.replace(/\\/g,'/')+'/.claude/',[,,x,y]=process.argv,nap=ms=>new Promise(r=>setTimeout(r,ms));
const call=async(act,want,ms)=>{const id='try-'+act+Date.now(),t0=Date.now();fs.writeFileSync(h+'sunflower-sword.json',JSON.stringify({act,id,w:900,at:t0,...(x?{x:+x,y:+y}:{})}));let last='';while(Date.now()-t0<ms){let s={};try{s=JSON.parse(fs.readFileSync(h+'sunflower-sword-pet.json','utf8'))}catch(e){}if(s.id===id&&s.say!==last){last=s.say;console.log(act,last,Date.now()-t0,'毫秒')}if(last===want||last==='no')return last;await nap(10)}console.log(act,'没下文')};
(async()=>{if(await call('pull','out',7000)==='out'){await nap(1600);await call('back','in',5000)}})()
