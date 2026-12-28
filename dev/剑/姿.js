/* 她拿着剑的两个姿势：sjump（从石头上跳下来，照片子最后一格改的，位置一模一样）、splant（落地插在脚边，照站姿改的）。装成 arms.bin，格式同 reel.bin */
const FIG=660,CW=860,CH=1440,FX=430,FY=1180,pu=FIG/831;
const O=n=>pic(R+encodeURIComponent('原')+'/'+encodeURIComponent(n)+'.png');
const place=(c,k,fx,fy)=>{const o=mk(CW,CH),g=o.getContext('2d',{willReadFrequently:true}),s=small(c,c.width*k,c.height*k);g.drawImage(s,FX-fx*k,FY-fy*k);return o};
const a=key(await O('跳回2'));tidy(a,4000);const ka=pu/(.72533*2.125),A=place(a,ka,360*2.125,1045.8*2.125);
/* 插地那张和站姿比：找缩放、位移，让脸和头发对得最准 */
const b=key(await O('插地'));tidy(b,4000);const base=await girl('base'),bw=438,bh=584,B1=small(base,bw,bh).getContext('2d').getImageData(0,0,bw,bh).data;const b2=small(b,b.width/2,b.height/2);let best=[1e18];
const test=(s,dx,dy)=>{const c=mk(bw,bh),g=c.getContext('2d',{willReadFrequently:true});g.drawImage(b2,dx,dy,bw*s*b2.width/876,bh*s*b2.height/1168);const d=g.getImageData(0,0,bw,bh).data;let e=0;for(let y=100;y<300;y+=3)for(let x=150;x<330;x+=3){const i=(y*bw+x)*4;for(let k=0;k<4;k++){const q=d[i+k]-B1[i+k];e+=q*q}}return e};
for(const st of [[.96,1.05,.01,8,2],[0,0,.0025,2,.5]]){const c0=best.length>1?best:[0,1,0,0];const s0=st[0]||c0[1]-.0075,s1=st[1]||c0[1]+.0075;for(let s=s0;s<=s1+1e-9;s+=st[2])for(let dx=c0[2]-st[3];dx<=c0[2]+st[3];dx+=st[4])for(let dy=c0[3]-st[3]-(st[0]?8:0);dy<=c0[3]+st[3]+(st[0]?8:0);dy+=st[4]){const e=test(s,dx,dy);if(e<best[0])best=[e,s,dx,dy]}}
const [,s,dx,dy]=best;/* al_base 半幅坐标 = b2 半幅坐标 × s + (dx,dy) → 站姿的脚 (438,1090) 在 b 里 */
const zb=s*bw/b.width,fx=(219-dx)/zb,fy=(545-dy)/zb,kb=pu*GIRL*2*zb,B=place(b,kb,fx,fy);
/* 剑在这张里的位置：左边那一溜金色圆头的顶、剑身切口、护手多宽 */
const d=B.getContext('2d').getImageData(0,0,CW,CH).data,al=(x,y)=>d[(y*CW+x)*4+3];let top=CH,cut=0,gl=CW,gr=0;for(let y=0;y<CH;y++)for(let x=0;x<CW;x++)if(al(x,y)>128&&x<FX-130*pu){if(y<top&&x>FX-300*pu&&x<FX-170*pu&&y>FY-620*pu)top=y;if(x<gl&&y>FY-420*pu&&y<FY-280*pu)gl=x}
const mid=[];for(let y=FY-150;y<FY-60;y+=6){let l=CW,r=0;for(let x=FX-300*pu|0;x<FX-150*pu;x++)if(al(x,y)>128){l=Math.min(l,x);r=Math.max(r,x)}mid.push([l,r])}for(let y=FY-40;y<CH;y++){let n=0;for(let x=FX-240*pu|0;x<FX-170*pu;x++)if(al(x,y)>128)n++;if(n>8)cut=y}
const deflate=async u=>new Uint8Array(await new Response(new Blob([u]).stream().pipeThrough(new CompressionStream('deflate-raw'))).arrayBuffer()),i32=n=>{const a=new Uint8Array(4);new DataView(a.buffer).setInt32(0,n,true);return a},i16=n=>{const a=new Uint8Array(2);new DataView(a.buffer).setInt16(0,n,true);return a};
const chunks=[new TextEncoder().encode('C1RL'),i32(1),i32(FX),i32(FY),i32(FIG),i32(2)];
for(const [n,c] of [['sjump',A],['splant',B]]){const [l,t,w,h]=bounds(c,6),e=c.getContext('2d').getImageData(l,t,w,h).data,q=mk(w,h),g=q.getContext('2d'),im=g.createImageData(w,h),m=new Uint8Array(w*h);for(let i=0;i<w*h;i++){const k=e[i*4+3];for(let j=0;j<3;j++)im.data[i*4+j]=Math.round(e[i*4+j]*k/255);im.data[i*4+3]=255;m[i]=k}g.putImageData(im,0,0);const jpg=new Uint8Array(await (await new Promise(r=>q.toBlob(r,'image/jpeg',.93))).arrayBuffer()),z=await deflate(m),nm=new TextEncoder().encode(n);chunks.push(new Uint8Array([nm.length]),nm,i16(l),i16(t),i16(w),i16(h),i32(jpg.length),jpg,i32(z.length),z)}
await save('_arms.bin',new Blob(chunks));
/* 并排看：站姿、插地、跳下来 */const o=mk(CW*1.5,CH/2),g=o.getContext('2d');g.fillStyle='#23202e';g.fillRect(0,0,o.width,o.height);const st=place(await girl('base'),pu*GIRL,438,1090);[st,B,A].forEach((c,i)=>g.drawImage(c,i*CW/2,0,CW/2,CH/2));g.strokeStyle='#ff0';g.beginPath();g.moveTo(0,FY/2);g.lineTo(o.width,FY/2);g.stroke();await save('_arms.jpg',o,'image/jpeg',.92);
const mx=mid.reduce((s,[l,r])=>s+(l+r)/2,0)/mid.length,mw=mid.reduce((s,[l,r])=>s+r-l,0)/mid.length;return {best:best.map(x=>+x.toFixed(4)),剑离脚:((FX-mx)/pu).toFixed(1),顶离地:((FY-top)/pu).toFixed(1),切口:((cut-FY)/pu).toFixed(1),剑身宽:(mw/pu).toFixed(1)}
