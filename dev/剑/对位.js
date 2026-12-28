/* 片子里的石堆和我们自己那张对不对得上：在几块石头上找最像的位移。片子 720×1280，起点图 1080×1920，正好差 1.5 倍 */
const v=document.createElement('video');v.muted=true;v.src=URL.createObjectURL(await (await fetch('/dev/%E5%BD%B1/%E5%8E%9F/%E6%8B%94%E5%89%911.mp4')).blob());await new Promise(r=>v.onloadeddata=r);
const ref=small(await pic(R+encodeURIComponent('起点')+'.png'),720,1280),A=ref.getContext('2d').getImageData(0,0,720,1280).data,lum=(d,x,y)=>{const i=(y*720+x)*4;return d[i]*.3+d[i+1]*.59+d[i+2]*.11};const out=[];
for(const t of [0,1,2.2,2.9,3.1,3.6]){await new Promise(r=>{v.onseeked=r;v.currentTime=t+.01});await new Promise(r=>setTimeout(r,60));const c=mk(720,1280),g=c.getContext('2d',{willReadFrequently:true});g.drawImage(v,0,0);const B=g.getImageData(0,0,720,1280).data;
 const best=(x0,y0,w,h)=>{let b=1e18,at=null;for(let dy=-4;dy<=4;dy++)for(let dx=-4;dx<=4;dx++){let s=0;for(let y=y0;y<y0+h;y+=2)for(let x=x0;x<x0+w;x+=2){const e=lum(A,x,y)-lum(B,x+dx,y+dy);s+=e*e}if(s<b){b=s;at=[dx,dy,Math.sqrt(s/(w*h/4)).toFixed(1)]}}return at};
 const avg=(d,x0,y0,w,h)=>{const s=[0,0,0];for(let y=y0;y<y0+h;y++)for(let x=x0;x<x0+w;x++){const i=(y*720+x)*4;for(let k=0;k<3;k++)s[k]+=d[i+k]}return s.map(q=>Math.round(q/(w*h)))};
 out.push([t,'左',best(110,1110,110,110),'中',best(290,1090,140,100),'右',best(520,1100,130,110),'颜色',avg(A,300,1100,100,60),avg(B,300,1100,100,60),'底',avg(B,20,20,40,40)].join(' '))}
return out
