/* 把 Gemini 画的图变成动画要用的：抠掉品红底、去掉右下角的水印、量出拱洞在哪儿、存成 webp */
const mk=(w,h)=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c},get=c=>c.getContext('2d',{willReadFrequently:true});
const img=u=>new Promise((r,j)=>{const i=new Image();i.onload=()=>r(i);i.onerror=()=>j(new Error('没有这张 '+u));i.src=u+'?'+Date.now()});
const D='/dev/'+encodeURIComponent('背景')+'/',pic=async n=>{const i=await img(D+encodeURIComponent('图')+'/'+n.split('/').map(encodeURIComponent).join('/')+'.png'),c=mk(i.width,i.height);get(c).drawImage(i,0,0);return c};
const save=async(c,n,q=.86)=>{const type=n.endsWith('png')?'image/png':n.endsWith('jpg')?'image/jpeg':'image/webp',b=await new Promise(r=>c.toBlob(r,type,q)),u=await new Promise(r=>{const f=new FileReader();f.onload=()=>r(f.result);f.readAsDataURL(b)});await fetch('/save?name='+encodeURIComponent(n),{method:'POST',body:u});return n+' '+c.width+'x'+c.height+' '+Math.round(b.size/1024)+'KB'};
/** 抠品红底。loose 越大，画里偏紫的地方越不会被当成底。从真正的底往外漫：连着底、又偏品红的才算边，画里面偏紫的颜色不动 */
function key(c,loose=46){const w=c.width,h=c.height,g=get(c),im=g.getImageData(0,0,w,h),d=im.data,N=w*h,A=new Float32Array(N).fill(1),M=new Float32Array(N),far=new Uint8Array(N),q=new Int32Array(N);let n=0;
  for(let i=0;i<N;i++){M[i]=Math.min(d[i*4],d[i*4+2])-d[i*4+1];if(M[i]>112){far[i]=1;q[n++]=i}}
  for(let k=0;k<n;k++){const i=q[k],x=i%w,s=far[i];if(s>=9)continue;for(const j of [x?i-1:-1,x<w-1?i+1:-1,i-w,i+w])if(j>=0&&j<N&&!far[j]&&M[j]>loose*.55){far[j]=s+1;q[n++]=j}}
  for(let i=0;i<N;i++)if(far[i]){const a=1-Math.max(0,Math.min(1,(M[i]-loose)/(236-loose)));A[i]=a<.07?0:a}
  /* 离底 14 个像素以内的，偏品红的都压回去：半透明的叶影里掺了底色 */
  {const nr=new Uint8Array(N);let m=0;for(let i=0;i<N;i++)if(far[i]){nr[i]=1;q[m++]=i}for(let k=0;k<m;k++){const i=q[k],x=i%w;if(nr[i]>14)continue;for(const j of [x?i-1:-1,x<w-1?i+1:-1,i-w,i+w])if(j>=0&&j<N&&!nr[j]){nr[j]=nr[i]+1;q[m++]=j;const v=Math.min(d[j*4],d[j*4+2])-d[j*4+1]-9;if(v>0){d[j*4]-=v;d[j*4+2]-=v}}}}
  /* 不要的小碎块：水印、零星的点 */
  const seen=new Uint8Array(N),st=q;for(let s=0;s<N;s++){if(seen[s]||A[s]<=.02)continue;let n=0,k=0;st[n++]=s;seen[s]=1;while(k<n){const i=st[k++],x=i%w;for(const j of [x?i-1:-1,x<w-1?i+1:-1,i-w,i+w])if(j>=0&&j<N&&!seen[j]&&A[j]>.02){seen[j]=1;st[n++]=j}}if(n<5200)for(let q=0;q<n;q++)A[st[q]]=0}
  /* 边上的颜色掺了品红：减掉；太淡的、减不干净的取旁边实的 */
  const o=new Uint8ClampedArray(d),lim=loose*.35;for(let i=0;i<N;i++){const a=A[i];if(a<=0){o[i*4]=o[i*4+1]=o[i*4+2]=o[i*4+3]=0;continue}if(far[i]){let r=(d[i*4]-(1-a)*255)/a,G=d[i*4+1]/a,b=(d[i*4+2]-(1-a)*255)/a;const x=i%w,y=i/w|0;if(a<.80||Math.min(r,b)-G>lim){let n=0,R=0,V=0,B=0;for(let v=-4;v<=4;v++)for(let u=-4;u<=4;u++){const X=x+u,Y=y+v;if(X<0||Y<0||X>=w||Y>=h)continue;const j=Y*w+X;if(!far[j]){const k=1/(1+u*u+v*v);n+=k;R+=d[j*4]*k;V+=d[j*4+1]*k;B+=d[j*4+2]*k}}if(n){r=R/n;G=V/n;b=B/n}}const m=Math.min(r,b)-G;if(m>lim){r-=m-lim;b-=m-lim}o[i*4]=r;o[i*4+1]=G;o[i*4+2]=b}o[i*4+3]=Math.round(a*255)}
  const t=mk(w,h);get(t).putImageData(new ImageData(o,w,h),0,0);return {c:t,A,w,h}}
function grow(m,w,h,r){let a=m;for(let k=0;k<r;k++){const b=new Uint8Array(a);for(let y=0;y<h;y++)for(let x=0;x<w;x++){const i=y*w+x;if(a[i])continue;if(x&&a[i-1]||x<w-1&&a[i+1]||y&&a[i-w]||y<h-1&&a[i+w])b[i]=1}a=b}return a}
/** 拱洞：从 (.74,.6) 往四周走到墙为止，回来 [左, 右, 顶, 底]，都是几分之几。门槛以下不算 */
function hole(k,fx=.74,fy=.62){const {A,w,h}=k,at=(x,y)=>A[y*w+x],cx=Math.round(fx*w),cy=Math.round(fy*h);let l=cx,r=cx,t=cy,b=cy;while(l>0&&at(l,cy)<.5)l--;while(r<w-1&&at(r,cy)<.5)r++;const mid=(l+r)>>1;while(t>0&&at(mid,t)<.5)t--;while(b<h-1&&at(mid,b)<.5)b++;return [l/w,r/w,t/h,b/h].map(v=>+v.toFixed(4))}
/** 最下面那条水线在哪儿（几分之几），和左右两头 */
function foot(k,x0=0,x1=1){const {A,w,h}=k;let ys=[];for(let x=Math.round(x0*w);x<x1*w;x+=7){let y=h-1;while(y>0&&A[y*w+x]<.5)y--;if(y>h*.5)ys.push(y)}ys.sort((a,b)=>a-b);let l=0,r=w-1;const y=ys[ys.length>>1]-6;while(l<w&&A[y*w+l]<.5)l++;while(r>0&&A[y*w+r]<.5)r--;return {y:+(ys[ys.length>>1]/h).toFixed(4),lo:+(ys[ys.length*.1|0]/h).toFixed(4),hi:+(ys[ys.length*.9|0]/h).toFixed(4),l:+(l/w).toFixed(4),r:+(r/w).toFixed(4)}}
const over=(c,col,k=1)=>{const o=mk(c.width*k|0,c.height*k|0),g=get(o);g.imageSmoothingQuality='high';g.fillStyle=col;g.fillRect(0,0,o.width,o.height);g.drawImage(c,0,0,o.width,o.height);return o};
