/* 合成后的关键画排一页看（al_名字.png 是蓝底的成品）：SEE=[名字…] */
const V=mk(330*6,450*Math.ceil(SEE.length/6)),g=V.getContext('2d');g.imageSmoothingQuality='high';g.fillStyle='#1d1d2c';g.fillRect(0,0,V.width,V.height);
for(let i=0;i<SEE.length;i++){const c=await canvasOf(D+'al_'+encodeURIComponent(SEE[i])+'.png');keyIt(c);const x=i%6*330,y=(i/6|0)*450;g.drawImage(c,145,185,590,940,x+15,y+15,300,430);g.fillStyle='#fff';g.font='bold 16px Arial';g.fillText(SEE[i],x+6,y+16)}return save(V,'_p1.jpg',.93)
