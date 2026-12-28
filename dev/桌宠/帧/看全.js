/* 所有过渡逐格排开：每行一段（起点、5 张补的、终点）。NAMES 是各段名字，从第 FIRST 段看起，看 ROWS 段 */
const W0=200,H0=300,V=mk(W0*7,H0*ROWS),g=V.getContext('2d');g.imageSmoothingQuality='high';g.fillStyle='#265dfd';g.fillRect(0,0,V.width,V.height);
for(let r=0;r<ROWS&&FIRST+r<NAMES.length;r++){const p=FIRST+r,list=[];for(let k=0;k<=5;k++)list.push(p*12+k);list.push(p*12+6);const fs=await frames(D+'%E7%89%87_all.mp4',list,12);fs.forEach((f,i)=>g.drawImage(f,145,185,590,940,i*W0,r*H0,W0,H0-2));g.fillStyle='#ff0';g.font='bold 16px Arial';g.fillText(NAMES[p],4,r*H0+16)}return save(V,'_p1.jpg',.9)
