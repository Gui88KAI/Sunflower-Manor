/* 拔剑的片子：照 PLAN 一格一格取，抠掉蓝底，裁到有东西的地方，装成 pull.bin（格式和 reel.bin 一样，名字是第几帧）。
   前面要接上 影/库.js、影/烘.js 的上半截（着色器和 studio、blueOf、bodyMask） */
const OUTFPS=60;
/* 每一格取自哪段的第几格 */
const list=PLAN;const byFile={};list.forEach(([f,i],n)=>{(byFile[f]=byFile[f]||new Map());const m=byFile[f];if(!m.has(i))m.set(i,[]);m.get(i).push(n)});
const W=720,H=1280,S=studio(W,H),{gl}=S,PK=S.prog(KEY),PT=S.prog(TRUST),PF=S.prog(FILL);
const tY=S.tex(W,H,gl.R8),tU=S.tex(W/2,H/2,gl.R8),tV=S.tex(W/2,H/2,gl.R8),k1=S.fbo(S.tex(W,H,gl.RGBA8)),k2=S.fbo(S.tex(W,H,gl.RGBA8,true)),k3=S.fbo(S.tex(W,H,gl.RGBA8));let mask=null;
const frames=new Array(list.length);let blue=null;
const cook=async p=>{if(!blue)blue=blueOf(p);const mm=bodyMask(p,blue);if(!mask)mask=S.tex(mm.w,mm.h,gl.R8);S.put(mask,mm.o);S.put(tY,p.Y);S.put(tU,p.U);S.put(tV,p.V);
 S.run(PK,k1,[['uY',tY],['uU',tU],['uV',tV],['uMask',mask]],u=>{gl.uniform3f(u('uBlue'),...blue);gl.uniform4i(u('uBox'),0,0,W,H);gl.uniform1f(u('uWarm'),.7)});
 S.run(PT,k2,[['s',k1]]);gl.bindTexture(gl.TEXTURE_2D,k2.t);gl.generateMipmap(gl.TEXTURE_2D);
 S.run(PF,k3,[['s',k2],['k',k1]],u=>{gl.uniformMatrix3fv(u('uM'),false,[1,0,0,0,1,0,0,0,1]);gl.uniform3f(u('uAdd'),0,0,0)});return S.read(k3,true)};
const deflate=async u=>new Uint8Array(await new Response(new Blob([u]).stream().pipeThrough(new CompressionStream('deflate-raw'))).arrayBuffer());
/** 直的颜色、直的透明度 → 预乘在黑底上的 jpg 加一张压过的透明度 */
const pack=async d=>{let l=W,r=0,t=H,b=0;for(let y=0;y<H;y++)for(let x=0;x<W;x++)if(d[(y*W+x)*4+3]>8){if(x<l)l=x;if(x>r)r=x;if(y<t)t=y;if(y>b)b=y}l&=~1;t&=~1;const w=r-l+1,h=b-t+1,c=mk(w,h),g=c.getContext('2d'),im=g.createImageData(w,h),al=new Uint8Array(w*h);for(let y=0;y<h;y++)for(let x=0;x<w;x++){const i=((y+t)*W+x+l)*4,j=(y*w+x),a=d[i+3];for(let k=0;k<3;k++)im.data[j*4+k]=Math.round(d[i+k]*a/255);im.data[j*4+3]=255;al[j]=a<14?0:a>241?255:(a&0xF8)|4}g.putImageData(im,0,0);return {l,t,w,h,jpg:new Uint8Array(await (await new Promise(q=>c.toBlob(q,'image/jpeg',.84))).arrayBuffer()),z:await deflate(al)}};
const show=new Set(PEEK),seen=[];
for(const f in byFile){const m=await load(f);await decode(m,async(fr,i)=>{const p=await planes(fr);fr.close();const d=await cook(p);/* 缝以下全是不动的石头，用我们自己那张，片子里的不要：小一半 */for(let y=1058;y<H;y++){const k=Math.max(0,1-(y-1058)/8);for(let x=0;x<W;x++)d[(y*W+x)*4+3]*=k}const q=await pack(d);for(const n of byFile[f].get(i)){frames[n]=q;if(show.has(n)){const c=mk(W,H),g=c.getContext('2d'),im=g.createImageData(W,H);im.data.set(d);g.putImageData(im,0,0);seen.push([n,c])}}},new Set(byFile[f].keys()))}
const chunks=[],i32=n=>{const a=new Uint8Array(4);new DataView(a.buffer).setInt32(0,n,true);return a},i16=n=>{const a=new Uint8Array(2);new DataView(a.buffer).setInt16(0,n,true);return a};let miss=0;
chunks.push(new TextEncoder().encode('C1RL'),i32(OUTFPS),i32(360),i32(1046),i32(603),i32(frames.length));
frames.forEach((q,n)=>{if(!q){miss++;return}const nm=new TextEncoder().encode(String(n));chunks.push(new Uint8Array([nm.length]),nm,i16(q.l),i16(q.t),i16(q.w),i16(q.h),i32(q.jpg.length),q.jpg,i32(q.z.length),q.z)});
const blob=new Blob(chunks);if(!miss)await save('_pull.bin',blob);
if(seen.length){seen.sort((a,b)=>a[0]-b[0]);const cw=PEEKW||240,ch=Math.round(cw*H/W),cols=Math.min(8,seen.length),o=mk(cw*cols,ch*Math.ceil(seen.length/cols)),g=o.getContext('2d');g.fillStyle='#23202e';g.fillRect(0,0,o.width,o.height);g.imageSmoothingQuality='high';seen.forEach(([n,c],i)=>{const x=i%cols*cw,y=(i/cols|0)*ch;g.drawImage(c,x,y,cw,ch);g.fillStyle='#fff';g.font='14px Arial';g.fillText(n,x+4,y+15)});await save('_peek.jpg',o.toDataURL('image/jpeg',.92))}
return {n:frames.length,miss,kb:blob.size>>10,blue:blue.map(x=>Math.round(x*255))}
