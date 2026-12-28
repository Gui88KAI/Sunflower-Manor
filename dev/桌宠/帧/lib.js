/* 抠图、拼图的小工具，尺寸跟着图走：先 size(宽,高)。从 ../lib.js 改来 */
let S=1,W=0,H=0,N=0;const size=(w,h,s=1)=>{W=w;H=h;N=w*h;S=s};
const dataOf=c=>c.getContext('2d',{willReadFrequently:true}).getImageData(0,0,c.width,c.height).data;
const canvasOf=async(u,k=1)=>{const i=typeof u==='string'?await img(u):u,c=mk(Math.round(i.width*k),Math.round(i.height*k)),g=c.getContext('2d',{willReadFrequently:true});g.imageSmoothingQuality='high';g.drawImage(i,0,0,c.width,c.height);return c};
const M=()=>new Uint8Array(N),idx=(x,y)=>Math.round(y*S)*W+Math.round(x*S);
/** 多边形填实 */
const poly=(...ps)=>{const c=mk(W,H),g=c.getContext('2d',{willReadFrequently:true});g.fillStyle='#fff';for(const p of ps){g.beginPath();p.forEach((a,i)=>g[i?'lineTo':'moveTo'](a[0]*S,a[1]*S));g.closePath();g.fill()}const d=g.getImageData(0,0,W,H).data,m=M();for(let i=0;i<N;i++)m[i]=d[i*4+3]>127?1:0;return m};
const and=(a,b)=>{const m=M();for(let i=0;i<N;i++)m[i]=a[i]&b[i];return m},or=(...l)=>{const m=M();for(const a of l)for(let i=0;i<N;i++)m[i]|=a[i];return m},not=a=>{const m=M();for(let i=0;i<N;i++)m[i]=a[i]?0:1;return m},sub=(a,b)=>{const m=M();for(let i=0;i<N;i++)m[i]=a[i]&&!b[i]?1:0;return m};
/** 从种子往外漫，pass(下标) 说能不能走 */
const flood=(seeds,pass)=>{const m=M(),q=[];for(const s of seeds){const i=Array.isArray(s)?idx(...s):s;if(pass(i)&&!m[i]){m[i]=1;q.push(i)}}for(let k=0;k<q.length;k++){const i=q[k],x=i%W;for(const j of [x?i-1:-1,x<W-1?i+1:-1,i-W,i+W])if(j>=0&&j<N&&!m[j]&&pass(j)){m[j]=1;q.push(j)}}return m};
/** 离这块多远（像素，近似），最多算到 max */
const dist=(m,max)=>{const d=new Float32Array(N).fill(1e9),q=[[]];for(let i=0;i<N;i++)if(m[i])d[i]=0;const a=1,b=1.414;for(let y=0;y<H;y++)for(let x=0;x<W;x++){const i=y*W+x;if(x)d[i]=Math.min(d[i],d[i-1]+a);if(y){d[i]=Math.min(d[i],d[i-W]+a);if(x)d[i]=Math.min(d[i],d[i-W-1]+b);if(x<W-1)d[i]=Math.min(d[i],d[i-W+1]+b)}}for(let y=H-1;y>=0;y--)for(let x=W-1;x>=0;x--){const i=y*W+x;if(x<W-1)d[i]=Math.min(d[i],d[i+1]+a);if(y<H-1){d[i]=Math.min(d[i],d[i+W]+a);if(x<W-1)d[i]=Math.min(d[i],d[i+W+1]+b);if(x)d[i]=Math.min(d[i],d[i+W-1]+b)}}return d};
const grow=(m,r)=>{const d=dist(m,r),o=M();for(let i=0;i<N;i++)o[i]=d[i]<=r?1:0;return o},shrink=(m,r)=>not(grow(not(m),r)),close=(m,r)=>shrink(grow(m,r),r),open=(m,r)=>grow(shrink(m,r),r);
/** 连成一片的各块 */
const blobs=m=>{const seen=M(),out=[];for(let s=0;s<N;s++){if(!m[s]||seen[s])continue;const q=[s];seen[s]=1;let l=W,r=0,t=H,b=0;for(let k=0;k<q.length;k++){const i=q[k],x=i%W,y=i/W|0;l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);for(const j of [x?i-1:-1,x<W-1?i+1:-1,i-W,i+W])if(j>=0&&j<N&&m[j]&&!seen[j]){seen[j]=1;q.push(j)}}out.push({n:q.length,box:[l/S,t/S,(r-l+1)/S,(b-t+1)/S],px:q})}return out};
const hsv=(D,i)=>{const r=D[i*4],g=D[i*4+1],b=D[i*4+2],a=Math.max(r,g,b),z=Math.min(r,g,b),d=a-z;let h=d?(a===r?((g-b)/d+6)%6:a===g?(b-r)/d+2:(r-g)/d+4)*60:0;return [h,a?d/a:0,a/255]};
/** 白底去掉：和外面连着的白，加上中间露出来的几个洞；边上那一两个像素按“线的颜色掺了多少白”算透明度 */
const matte=(D,holes,block,deep)=>{const white=i=>Math.min(D[i*4],D[i*4+1],D[i*4+2])>=247;const seeds=[];for(let x=0;x<W;x+=8)seeds.push(x,(H-1)*W+x);for(let y=0;y<H;y+=8)seeds.push(y*W,y*W+W-1);let bg=or(flood(seeds,i=>white(i)&&!(deep&&deep[i])),flood(holes||[],i=>!(block&&block[i])&&Math.min(D[i*4],D[i*4+1],D[i*4+2])>=232));{/* 贴着外面的一点灰白渣也算外面 */const d0=dist(bg,12),e=M();for(let i=0;i<N;i++)if(!bg[i]&&d0[i]<4.5*S&&!(deep&&deep[i])){const a=Math.max(D[i*4],D[i*4+1],D[i*4+2]),z=Math.min(D[i*4],D[i*4+1],D[i*4+2]);e[i]=z>=224&&a-z<16?1:0}const s=[];for(let i=W;i<N-W;i++)if(e[i]&&(bg[i-1]||bg[i+1]||bg[i-W]||bg[i+W]))s.push(i);bg=or(bg,flood(s,i=>e[i]))}
  const near=dist(bg,6),A=new Float32Array(N),C=new Float32Array(N*3);
  for(let i=0;i<N;i++){const r=D[i*4],g=D[i*4+1],b=D[i*4+2];C[i*3]=r;C[i*3+1]=g;C[i*3+2]=b;if(bg[i]){A[i]=0;continue}if(near[i]>3.2){A[i]=1;continue}const x=i%W,y=i/W|0;let best=1e9,f=null;for(let v=-4;v<=4;v++)for(let u=-4;u<=4;u++){const X=x+u,Y=y+v;if(X<0||Y<0||X>=W||Y>=H)continue;const j=Y*W+X;if(bg[j])continue;const L=D[j*4]*.3+D[j*4+1]*.59+D[j*4+2]*.11;if(L<best){best=L;f=j}}const L=r*.3+g*.59+b*.11,a=Math.max(0,Math.min(1,(255-L)/Math.max(30,255-best)));A[i]=near[i]>2.2?Math.max(a,.0+Math.min(1,(near[i]-2.2)+a)):a;for(let k=0;k<3;k++)C[i*3+k]=D[f*4+k]}
  return {A,C,bg}};
/** 把一层画到画布上：m 是 0–1 的浓淡，C 颜色 */
const layer=(C,m)=>{const c=mk(W,H),g=c.getContext('2d',{willReadFrequently:true}),d=g.createImageData(W,H);for(let i=0;i<N;i++){d.data[i*4]=C[i*3];d.data[i*4+1]=C[i*3+1];d.data[i*4+2]=C[i*3+2];d.data[i*4+3]=Math.round(Math.max(0,Math.min(1,m[i]))*255)}g.putImageData(d,0,0);return c};
/** 硬边的块变成一两个像素宽的软边 */
const soft=(m,r=.8)=>{const c=mk(W,H),g=c.getContext('2d',{willReadFrequently:true}),d=g.createImageData(W,H);for(let i=0;i<N;i++){d.data[i*4+3]=m[i]?255:0}g.putImageData(d,0,0);const o=mk(W,H),q=o.getContext('2d',{willReadFrequently:true});q.filter='blur('+r+'px)';q.drawImage(c,0,0);const e=q.getImageData(0,0,W,H).data,f=new Float32Array(N);for(let i=0;i<N;i++)f[i]=e[i*4+3]/255;return f};
/** 排成一张看：一层一格，灰底 */
const sheet=async(list,name,k=.5,cols=5)=>{const w=W*k|0,h=H*k|0,c=mk(w*Math.min(cols,list.length),h*Math.ceil(list.length/cols)),g=c.getContext('2d');list.forEach(([n,l],i)=>{const x=i%cols*w,y=(i/cols|0)*h;g.fillStyle=i%2?'#6a86a8':'#7b97b8';g.fillRect(x,y,w,h);g.imageSmoothingQuality='high';g.drawImage(l,x,y,w,h);g.fillStyle='#fff';g.font='16px Arial';g.fillText(n,x+6,y+18)});return save(c,name,.9)};
const BLUE=[38,93,253],HALF=[876,1168],FULL=[1752,2336],D='/dev/%E6%A1%8C%E5%AE%A0/%E5%B8%A7/';
/** 去蓝底：按“蓝得多厉害”算透明度，颜色反算回去 */
const keyIt=c=>{const g=c.getContext('2d',{willReadFrequently:true}),im=g.getImageData(0,0,c.width,c.height),d=im.data,w=c.width,h=c.height;const bg=[0,0,0];let n=0;for(const [x,y] of [[2,2],[w-3,2],[2,h-3],[w-3,h-3],[w>>1,2],[2,h>>1],[w-3,h>>1]]){const i=(y*w+x)*4;bg[0]+=d[i];bg[1]+=d[i+1];bg[2]+=d[i+2];n++}for(let k=0;k<3;k++)bg[k]/=n;const full=bg[2]-Math.max(bg[0],bg[1]);
 for(let i=0;i<d.length;i+=4){const b=d[i+2]-Math.max(d[i],d[i+1]);let a=1-(b-full*.06)/(full*.82);a=a<0?0:a>1?1:a;if(a<1){if(a<.04){d[i+3]=0;continue}for(let k=0;k<3;k++)d[i+k]=Math.max(0,Math.min(255,(d[i+k]-(1-a)*bg[k])/a));d[i+3]=Math.round(a*255)}else d[i+3]=255}g.putImageData(im,0,0);return c};
const scaled=(c,w,h)=>{const o=mk(w,h),g=o.getContext('2d',{willReadFrequently:true});g.imageSmoothingQuality='high';g.drawImage(c,0,0,w,h);return o};
const onBlue=c=>{const o=mk(c.width,c.height),g=o.getContext('2d',{willReadFrequently:true});g.fillStyle='rgb('+BLUE+')';g.fillRect(0,0,c.width,c.height);g.drawImage(c,0,0);return o};
