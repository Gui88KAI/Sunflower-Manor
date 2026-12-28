/* 把抠好的正面、侧面摆到纯蓝底的 3:4 画布上，当画动作的底图。脚底在同一条线上 */
const out={};for(const [n,cx] of [['front',0],['side',0]]){const c=await canvasOf('/dev/%E6%A1%8C%E5%AE%A0/%E5%B8%A7/c2_'+n+'_cut.png');size(c.width,c.height);const d=dataOf(c);let l=W,r=0,t=H,b=0;for(let i=0;i<N;i++)if(d[i*4+3]>60){const x=i%W,y=i/W|0;l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y)}
 /* 靴子中间：最下面一截的左右中点 */let fl=W,fr=0;for(let y=b-60;y<=b;y++)for(let x=0;x<W;x++)if(d[(y*W+x)*4+3]>60){fl=Math.min(fl,x);fr=Math.max(fr,x)}
 const CW=1752,CH=2336,FX=876,FY=2180,k=mk(CW,CH),g=k.getContext('2d');g.fillStyle='#265dfd';g.fillRect(0,0,CW,CH);const dx=FX-(fl+fr)/2,dy=FY-b;g.drawImage(c,dx,dy);await save(k,'base_'+n+'.png');out[n]={dx,dy,feet:[(fl+fr)/2,b],box:[l,t,r,b]}}return out
