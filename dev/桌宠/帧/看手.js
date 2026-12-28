/* 放大看几段的手：LIST=[[第几段,名字,[x,y,宽,高]]…] 半尺寸坐标，每段一行 */
const rows=[];for(const [p,n,[x,y,w,h]] of LIST){const fr=[];for(let k=0;k<=6;k++)fr.push(p*12+k);rows.push([n,x,y,w,h,await frames(D+'%E7%89%87_all.mp4',fr,12)])}
const CW=230,V=mk(CW*7,rows.reduce((a,r)=>a+Math.round(CW*r[4]/r[3]),0)),g=V.getContext('2d');g.imageSmoothingQuality='high';let Y=0;for(const [n,x,y,w,h,fs] of rows){const rh=Math.round(CW*h/w);fs.forEach((f,i)=>g.drawImage(f,x,y,w,h,i*CW,Y,CW-2,rh-2));g.fillStyle='#ff0';g.font='bold 16px Arial';g.fillText(n,4,Y+16);Y+=rh}return save(V,'_p2.jpg',.92)
