/* 出场视频（主机转好的 48 帧版）逐帧抠绿、裁到有东西的那一块，装成 intro.bin，格式和 reel.bin 一样（名字是第几帧）。FROM、TO 秒 */
const b=await (await fetch('/'+encodeURIComponent('素材')+'/'+encodeURIComponent('出场视频')+'/'+encodeURIComponent('收到')+'/portal48.mp4')).blob(),v=document.createElement('video');v.muted=true;v.src=URL.createObjectURL(b);await new Promise(r=>v.onloadeddata=r);
const W0=v.videoWidth,H0=v.videoHeight,FPS=48,c=mk(W0,H0),g=c.getContext('2d',{willReadFrequently:true});
const at=async i=>{await new Promise(r=>{v.onseeked=r;v.currentTime=(i+.5)/FPS});await new Promise(r=>setTimeout(r,45));g.clearRect(0,0,W0,H0);g.drawImage(v,0,0);return keyGreen(c)};
/** 这张图里不透明的范围；feet 再量脚底中间 */
const box=(d,w,h,min)=>{let l=w,r=0,t=h,bt=0;for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(d[(y*w+x)*4+3]>min){if(x<l)l=x;if(x>r)r=x;if(y<t)t=y;if(y>bt)bt=y}return [l,t,r,bt]};
const feet=(d,w,b)=>{let l=w,r=0;for(let y=b[3]-22;y<=b[3];y++)for(let x=0;x<w;x++)if(d[(y*w+x)*4+3]>128){if(x<l)l=x;if(x>r)r=x}return [(l+r)/2,b[3]]};
const chunks=[],int32=n=>{const a=new Uint8Array(4);new DataView(a.buffer).setInt32(0,n,true);chunks.push(a)},int16=n=>{const a=new Uint8Array(2);new DataView(a.buffer).setInt16(0,n,true);chunks.push(a)};
const deflate=async u=>new Uint8Array(await new Response(new Blob([u]).stream().pipeThrough(new CompressionStream('deflate-raw'))).arrayBuffer());
let n=0,last=null;const i0=Math.round(FROM*FPS),i1=Math.round(TO*FPS);
for(let i=i0;i<i1;i++){const k=await at(i),d=k.getContext('2d').getImageData(0,0,W0,H0).data;let [l,t,r,bt]=box(d,W0,H0,8);if(r<l){l=t=0;r=bt=1}l&=~1;t&=~1;const w=r-l+1,h=bt-t+1;
 const col=mk(w,h),cg=col.getContext('2d');cg.fillStyle='#000';cg.fillRect(0,0,w,h);cg.drawImage(k,l,t,w,h,0,0,w,h);const jpg=new Uint8Array(await (await new Promise(res=>col.toBlob(res,'image/jpeg',.84))).arrayBuffer());
 const al=new Uint8Array(w*h);for(let y=0;y<h;y++)for(let x=0;x<w;x++){const q=d[((y+t)*W0+x+l)*4+3];al[y*w+x]=q<14?0:q>241?255:(q&0xF8)|4}/* 视频噪点让透明度很难压小，分 32 级就够 */const z=await deflate(al),nm=new TextEncoder().encode(String(n));chunks.push(new Uint8Array([nm.length]),nm);int16(l);int16(t);int16(w);int16(h);int32(jpg.length);chunks.push(jpg);int32(z.length);chunks.push(z);n++;if(i===i1-1){const bb=box(d,W0,H0,128);last={box:bb,feet:feet(d,W0,bb)}}}
/* 和站姿比个头：让交接那一下大小、脚的位置对得上 */
const me=await canvasOf(D+'al_base_front.png');keyIt(me);const md=me.getContext('2d').getImageData(0,0,me.width,me.height).data,mb=box(md,me.width,me.height,128),mf=feet(md,me.width,mb),SC=660/870;
const tallV=last.box[3]-last.box[1],tallB=(mb[3]-mb[1])*SC,fig=Math.round(tallV*660/tallB);
/* reel.bin 里脚底是 (FEET)，那个点和站姿图上量到的脚底中间差多少，一起补进来 */const dx=(mf[0]-438)*SC*tallV/tallB,dy=(mf[1]-1090)*SC*tallV/tallB;
const FX=Math.round(last.feet[0]-dx),FY=Math.round(last.feet[1]-dy);
const head=[new TextEncoder().encode('C1RL')];const H32=x=>{const a=new Uint8Array(4);new DataView(a.buffer).setInt32(0,x,true);head.push(a)};H32(FPS);H32(FX);H32(FY);H32(fig);H32(n);
const blob=new Blob([...head,...chunks]);await fetch('/save?name=intro.bin',{method:'POST',body:await new Promise(r=>{const f=new FileReader();f.onload=()=>r(f.result);f.readAsDataURL(blob)})});return {n,size:blob.size,FX,FY,fig,video:last,base:[mb,mf]}
