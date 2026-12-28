/* 画回来的图排成一页看：SEE=[名字…]，每行 COLS 张，只留身子那一块 */
const V=mk(320*COLS,430*Math.ceil(SEE.length/COLS)),g=V.getContext('2d');g.imageSmoothingQuality='high';g.fillStyle='#265dfd';g.fillRect(0,0,V.width,V.height);
for(let i=0;i<SEE.length;i++){const im=await img(D+encodeURIComponent('原')+'/'+SEE[i]+'.png'),k=im.width/1752,x=i%COLS*320,y=(i/COLS|0)*430;g.drawImage(im,290*k,370*k,1180*k,1880*k,x+25,y+20,270,430-28);g.fillStyle='#fff';g.font='bold 18px Arial';g.fillText(SEE[i],x+8,y+20)}return save(V,'_p1.jpg',.9)
