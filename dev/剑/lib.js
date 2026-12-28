/* 石中剑的素材都在这儿算。单位 u：她的脚到头顶是 831（和 Pet.cs 一样） */
const mk=(w,h)=>{const c=document.createElement('canvas');c.width=Math.round(w);c.height=Math.round(h);return c};
const save=async(name,c,t='image/png',q)=>{let u=c;if(c instanceof HTMLCanvasElement)u=c.toDataURL(t,q);else if(c instanceof Blob)u=await new Promise(r=>{const f=new FileReader();f.onload=()=>r(f.result);f.readAsDataURL(c)});await fetch('/save?name='+encodeURIComponent(name),{method:'POST',body:u})};
const R='/dev/'+encodeURIComponent('剑')+'/',P='/dev/'+encodeURIComponent('桌宠')+'/'+encodeURIComponent('帧')+'/';
const pic=async u=>{const i=new Image();i.src=u;await i.decode();const c=mk(i.naturalWidth,i.naturalHeight);c.getContext('2d',{willReadFrequently:true}).drawImage(i,0,0);return c};
/** 去蓝底：蓝得比红绿多多少就算透出多少底，颜色反算回去 */
const key=c=>{const g=c.getContext('2d',{willReadFrequently:true}),w=c.width,h=c.height,im=g.getImageData(0,0,w,h),d=im.data,bg=[0,0,0];let n=0;for(const [x,y] of [[2,2],[w-3,2],[2,h>>1],[w-3,h>>1],[w>>2,2]]){const i=(y*w+x)*4;for(let k=0;k<3;k++)bg[k]+=d[i+k];n++}for(let k=0;k<3;k++)bg[k]/=n;const full=bg[2]-Math.max(bg[0],bg[1]);
 for(let i=0;i<d.length;i+=4){const b=d[i+2]-Math.max(d[i],d[i+1]);let a=1-(b-full*.07)/(full*.83);a=a<0?0:a>1?1:a;if(a<1){if(a<.05){d[i]=d[i+1]=d[i+2]=d[i+3]=0;continue}for(let k=0;k<3;k++)d[i+k]=Math.max(0,Math.min(255,(d[i+k]-(1-a)*bg[k])/a));d[i+3]=Math.round(a*255)}}g.putImageData(im,0,0);return c};
/** 不透明的地方占哪一块；under 只看这一行以上 */
const bounds=(c,min=40,under=1e9)=>{const w=c.width,h=c.height,d=c.getContext('2d',{willReadFrequently:true}).getImageData(0,0,w,h).data;let l=w,r=-1,t=h,b=-1;for(let y=0;y<Math.min(h,under);y++)for(let x=0;x<w;x++)if(d[(y*w+x)*4+3]>min){if(x<l)l=x;if(x>r)r=x;if(y<t)t=y;if(y>b)b=y}return [l,t,r-l+1,b-t+1]};
/** 右下角那颗星标、零碎的点：只留够大的块 */
const tidy=(c,least)=>{const w=c.width,h=c.height,g=c.getContext('2d',{willReadFrequently:true}),im=g.getImageData(0,0,w,h),d=im.data,seen=new Uint8Array(w*h);let cut=0;for(let s=0;s<w*h;s++){if(seen[s]||d[s*4+3]<24)continue;const q=[s];seen[s]=1;for(let k=0;k<q.length;k++){const i=q[k],x=i%w;for(const j of [x?i-1:-1,x<w-1?i+1:-1,i-w,i+w])if(j>=0&&j<w*h&&!seen[j]&&d[j*4+3]>=24){seen[j]=1;q.push(j)}}if(q.length<least){cut++;for(const i of q)d[i*4]=d[i*4+1]=d[i*4+2]=d[i*4+3]=0}}g.putImageData(im,0,0);return cut};
const small=(c,w,h)=>{/* 一步缩太多会糊，先对半缩 */while(c.width>w*2.01){const n=mk(c.width/2,c.height/2),g=n.getContext('2d');g.imageSmoothingQuality='high';g.drawImage(c,0,0,n.width,n.height);c=n}const o=mk(w,h),g=o.getContext('2d',{willReadFrequently:true});g.imageSmoothingQuality='high';g.drawImage(c,0,0,o.width,o.height);return o};
/* 石堆：原图 2720×1530，一个原图像素是 STONE 单位；缝在 (1355,937)，她站在 (1355,900)，底边 1365 */
const STONE=.556,SLOT=[1355,937],STAND=[1355,900],FLOOR=1365;
/** 剑前面那块石头：缝以下的部分，盖住插进去的剑身 */
const FRONT=[[1180,1010],[1225,985],[1250,962],[1290,946],[1316,936],[1330,931],[1352,936],[1372,934],[1400,930],[1440,944],[1500,975],[1500,1380],[1180,1380]];
const stones=async()=>{const c=key(await pic(R+encodeURIComponent('原')+'/'+encodeURIComponent('石堆')+'.png'));tidy(c,900);return c};
const front=c=>{const o=mk(c.width,c.height),g=o.getContext('2d',{willReadFrequently:true});g.beginPath();FRONT.forEach(([x,y],i)=>g[i?'lineTo':'moveTo'](x,y));g.closePath();g.filter='blur(1.2px)';g.fill();g.filter='none';g.globalCompositeOperation='source-in';g.drawImage(c,0,0);return o};
/* 剑：LONG 是整把多长（单位），IN 是插进去多深（剑尖在缝下面多少） */
const LONG=600,DEEP=205;
const sword=async()=>{const c=key(await pic(R+encodeURIComponent('原')+'/'+encodeURIComponent('剑2')+'.png'));tidy(c,3000);const b=bounds(c),o=mk(b[2],b[3]);o.getContext('2d').drawImage(c,-b[0],-b[1]);return o};
/* 她：al_*.png 是 876×1168，脚底中间 (438,1090)，人高 870 */
const girl=async n=>key(await pic(P+'al_'+n+'.png'));const GIRL=831/870,FEET=[438,1090];
/** 摆成一张：k 是一个单位几个像素，ox,oy 是石堆底边中间在哪儿。parts 里要什么画什么 */
const scene=async(W,H,k,ox,oy,{who='base',lift=0,bg='#0046fe',up=0}={})=>{const c=mk(W,H),g=c.getContext('2d',{willReadFrequently:true});if(bg){g.fillStyle=bg;g.fillRect(0,0,W,H)}g.imageSmoothingQuality='high';const st=await stones(),q=STONE*k,X=ox-SLOT[0]*q,Y=oy-FLOOR*q,small_=small(st,st.width*q,st.height*q);g.drawImage(small_,X,Y);
 if(who){const m=await girl(who),z=GIRL*k;g.drawImage(small(m,m.width*z,m.height*z),X+STAND[0]*q-FEET[0]*z,Y+STAND[1]*q-FEET[1]*z)}
 const s=await sword(),h=LONG*k,w=h*s.width/s.height;g.drawImage(small(s,w,h),X+SLOT[0]*q-w/2,Y+SLOT[1]*q+(DEEP-up)*k-h);const f=front(st);g.drawImage(small(f,f.width*q,f.height*q),X,Y);return c};
