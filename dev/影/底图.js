/* 把站姿放到纯蓝的竖画布上，给生视频当起点。W×H 画布，宽占 K，脚在 F 高 */
const W=1440,H=2560,K=1.02,F=.93;const im=new Image();im.src='/dev/%E5%BD%B1/%E7%AB%99%E5%A7%BF.webp';await im.decode();
const c=document.createElement('canvas');c.width=W;c.height=H;const g=c.getContext('2d');g.imageSmoothingQuality='high';g.fillStyle='#1F5BFF';g.fillRect(0,0,W,H);
const s=W*K/im.width,w=im.width*s,h=im.height*s;g.drawImage(im,(W-w)/2-W*.085,H*F-h,w,h);
const b=await new Promise(r=>c.toBlob(r,'image/png')),u=await new Promise(r=>{const f=new FileReader();f.onload=()=>r(f.result);f.readAsDataURL(b)});await fetch('/save?name=_base916.png',{method:'POST',body:u});return [im.width,im.height,s,(W-w)/2-W*.085,H*F-h,w,h]
