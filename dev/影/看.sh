#!/bin/bash
# 把一段视频排成一张看：bash dev/影/看.sh 名字 起点秒 间隔秒 张数 列数 格宽 [x,y,w,h 只看哪一块 0~1]   → dev/_v_名字.jpg
echo "const Q=['/dev/%E5%BD%B1/'+encodeURIComponent('${D:-原}')+'/'+encodeURIComponent('$1')+'.mp4',$2,$3,$4,$5,$6,[${7:-0,0,1,1}],'_v_$1.jpg'];" > dev/_vq.js; cat >> dev/_vq.js <<'J'
const [url,t0,dt,n,cols,cw,B,out]=Q,b=await (await fetch(url)).blob(),v=document.createElement('video');v.muted=true;v.src=URL.createObjectURL(b);await new Promise((r,j)=>{v.onloadeddata=r;v.onerror=()=>j(new Error('open '+(v.error&&v.error.message)))});
const W=v.videoWidth,H=v.videoHeight,w=W*B[2],h=H*B[3],ch=Math.round(cw*h/w),o=document.createElement('canvas');o.width=cw*cols;o.height=ch*Math.ceil(n/cols);const g=o.getContext('2d');g.imageSmoothingQuality='high';
for(let i=0;i<n;i++){const t=Math.min(v.duration-.001,t0+i*dt);await new Promise(r=>{v.onseeked=r;v.currentTime=t});await new Promise(r=>setTimeout(r,25));const x=i%cols*cw,y=(i/cols|0)*ch;g.drawImage(v,W*B[0],H*B[1],w,h,x,y,cw,ch);g.fillStyle='#fff';g.font='15px Arial';g.fillText(t.toFixed(2),x+5,y+17)}
await fetch('/save?name='+encodeURIComponent(out),{method:'POST',body:o.toDataURL('image/jpeg',.9)});return [W,H,v.duration]
J
timeout 100 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/sheet.html" 700x500 @dev/_vq.js
