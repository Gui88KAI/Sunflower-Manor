const P=await load('paint.webp'),E=await load('eyes.webp'),EX=65,EY=289.5;
const full=smooth(data(P,GW,GH),GW,GH,2,46,2),SM=skinMask(full,GW,GH),inEye=(x,y)=>((x-205)/118)**2+((y-392)/66)**2<1;
/* 十字只认金色那些点，后面的头发不算 */const CR=smooth(data(P,GW,GH),GW,GH,1,30,1),cross=(x,y)=>{for(const [u,v] of [[0,0],[1,0],[-1,0],[0,1],[0,-1],[2,0],[-2,0]]){const i=((y+v)*GW+x+u)*3,[L,A,B]=lab(CR[i],CR[i+1],CR[i+2]);if(L>34&&L<(y<582?58:101)&&A<19&&B>14)return true}return false};
const gem=(x,y)=>Math.hypot(x-503,y-250)<63||(x>494&&x<542&&y>312&&y<404)||(x>314&&x<390&&y>536&&y<698&&cross(x,y));
const RAMP=[[0,[34,12,5]],[22,[92,40,12]],[40,[150,82,24]],[56,[204,132,42]],[70,[240,182,84]],[84,[255,222,146]],[100,[255,246,214]]],gold=h=>{const n=h.length===4?[1,2,3].map(i=>parseInt(h[i]+h[i],16)):[1,3,5].map(i=>parseInt(h.slice(i,i+2),16)),l=lab(...n)[0];let i=0;while(i<RAMP.length-2&&RAMP[i+1][0]<l)i++;const t=(l-RAMP[i][0])/(RAMP[i+1][0]-RAMP[i][0]);return hex(RAMP[i][1].map((v,c)=>Math.round(v+(RAMP[i+1][1][c]-v)*t)))};
const SW=108,SH=144,sd=fillIn(full,SM.map((v,i)=>v&&!inEye(i%GW,i/GW|0)?1:0),GW,GH,SW,SH),sc=mk(SW,SH);{const g=sc.getContext('2d'),D=g.createImageData(SW,SH);D.data.set(sd);for(let i=3;i<D.data.length;i+=4)D.data[i]=255;g.putImageData(D,0,0)}
const skin=await fills(sc,0,0,SW,SH,SW,SH,13,{ox:0,oy:0,s:6,eps:.45,min:5,R:1,sc:30,t:1,skip:5});
/* 垫在最下面的大块颜色：上面的色块之间有缝也不会露底 */
const base=await fills(P,0,0,1296,1728,GW/2,GH/2,4,{ox:0,oy:0,s:2,eps:1.1,min:160,R:3,sc:70,t:2,skip:20,dark:5,mask:(a,w,h)=>{const m=new Uint8Array(w*h);for(let i=0;i<w*h;i++)m[i]=SM[(i/w|0)*2*GW+(i%w)*2]||inEye(i%w*2,(i/w|0)*2)?1:0;return m}});
outline.far=(x,y)=>1+Math.max(0,Math.min(1,(x-330)/230))*1.3+(y<150?.35:0)+(y>700?.5:0);
const body=await fills(P,0,0,1296,1728,GW,GH,17,{ox:0,oy:0,s:1,eps:1.25,min:74,R:3,sc:54,t:2,skip:16,dark:7,mask:(a,w,h)=>{const m=new Uint8Array(w*h);for(let i=0;i<w*h;i++)m[i]=SM[i]||inEye(i%w,i/w|0)||gem(i%w,i/w|0)?1:0;return m}});
outline.far=null;
const gems=await fills(P,0,0,1296,1728,GW,GH,9,{ox:0,oy:0,s:1,eps:1.2,min:16,R:1,sc:40,t:1,skip:8,mask:(a,w,h)=>{const m=new Uint8Array(w*h);for(let i=0;i<w*h;i++)m[i]=gem(i%w,i/w|0)&&!SM[i]?0:1;return m}});gems.forEach(f=>f.c=gold(f.c));
/* 眼睛拆开：white 眼白和眼窝（瞳孔的地方用眼白补上），iris 瞳孔（能左右上下挪一点），lash 睫毛和上眼皮的黑边（盖在瞳孔上面）；half 半睁，shut 闭上 */
const IC=[205,397],IR=[50,48],crop=(im,sy)=>{const c=mk(609,389),g=c.getContext('2d',{willReadFrequently:true});g.drawImage(im,im===P?EX*2:0,im===P?EY*2:sy,609,389,0,0,609,389);return c};
const inIris=(x,y)=>((x-IC[0])/IR[0])**2+((y-IC[1])/IR[1])**2<1,XY=i=>[EX+(i%609)/2,EY+(i/609|0)/2];
const src=crop(P),SD=src.getContext('2d').getImageData(0,0,609,389),dark=(r,g,b)=>lab(r,g,b)[0]<25;
/* 上眼皮那道黑边：每一列从上往下，第一段连着的黑 */const lid=new Uint8Array(609*389);for(let x=0;x<609;x++){let on=0;for(let y=60;y<389;y++){const i=y*609+x,d=dark(SD.data[i*4],SD.data[i*4+1],SD.data[i*4+2]);if(d){on=1;lid[i]=1}else if(on){let more=0;for(let v=1;v<5;v++){const q=((y+v)*609+x)*4;if(y+v<389&&dark(SD.data[q],SD.data[q+1],SD.data[q+2]))more=1}if(!more||inIris(...XY(i))&&XY(i)[1]>366)break;lid[i]=1}if(on&&inIris(...XY(i))&&XY(i)[1]>368)break}}
const lidOr=(i)=>{const [x,y]=XY(i);return lid[i]&&!(inIris(x,y)&&y>366)||dark(SD.data[i*4],SD.data[i*4+1],SD.data[i*4+2])&&!inIris(x,y)};
/* 眼白：瞳孔和睫毛的地方挖掉，用旁边的眼白填 */const wc=mk(609,389),wg=wc.getContext('2d',{willReadFrequently:true});{const D=new ImageData(new Uint8ClampedArray(SD.data),609,389);for(let i=0;i<609*389;i++){const [x,y]=XY(i);if(((x-IC[0])/(IR[0]+5))**2+((y-IC[1])/(IR[1]+5))**2<1||lidOr(i))D.data[i*4+3]=0}const t=mk(609,389);t.getContext('2d').putImageData(D,0,0);wg.drawImage(t,0,0);for(const b of [4,9,20,44]){wg.globalCompositeOperation='destination-over';wg.filter=`blur(${b}px)`;for(let k=0;k<6;k++)wg.drawImage(t,0,0)}wg.filter='none'}
const eye=async(im,k,eps,min,keep,o)=>fills(im,0,0,609,389,609,389,k,{ox:EX,oy:EY,s:.5,D:1,eps,min,R:2,sc:44,t:1,skip:14,mask:(a,w,h)=>{const m=new Uint8Array(w*h);for(let i=0;i<w*h;i++)m[i]=keep(i,a)?0:1;return m},...o});
const sk=(i,a)=>isSkin(a[i*3],a[i*3+1],a[i*3+2]);
const white=await eye(wc,7,1.9,60,(i,a)=>{const [x,y]=XY(i);return inEye(x,y)&&(!sk(i,a)||Math.hypot((x-205)/66,(y-402)/40)<1)}),iris=await eye(src,12,1.4,26,i=>inIris(...XY(i))&&!lidOr(i),{R:1,sc:34}),lash=await eye(src,3,1.2,26,i=>inEye(...XY(i))&&lidOr(i),{R:1,sc:30});
const E1=crop(E,0),E3=crop(E,778),half=await eye(E1,9,1.7,50,(i,a)=>inEye(...XY(i))&&!sk(i,a)),shut=await eye(E3,4,1.9,60,(i,a)=>inEye(...XY(i))&&!sk(i,a));
const L=(await lines()).filter(l=>l.n>14);L.sort((a,b)=>a.o-b.o);
const isLash=l=>l.p.every(q=>q[0]>98&&q[0]<332&&q[1]>384&&q[1]<452);
const FACE={skin,base,body,gems,white,iris,lash,half,shut,lines:L.map(l=>({p:simplify(l.p,.75).map(v=>v.map(q=>+q.toFixed(1))),w:+l.w.toFixed(1),o:+l.o.toFixed(1),lash:isLash(l)?1:0}))};
await fetch('/save?name=_face.json',{method:'POST',body:'data:application/json;base64,'+btoa(unescape(encodeURIComponent(JSON.stringify(FACE))))});
const size=a=>a.reduce((s,f)=>s+f.d.length+34,0),G=a=>a.map(f=>`<path fill="${f.c}" stroke="${f.c}" d="${f.d}"/>`).join('');
const one=(e)=>`<svg xmlns="http://www.w3.org/2000/svg" viewBox="60 280 290 200"><rect x="0" y="0" width="648" height="864" fill="#b48f78"/><g stroke-width=".8">${e}</g></svg>`,mv=(x,y)=>G(white)+`<g transform="translate(${x} ${y})">${G(iris)}</g>`+G(lash);
const cells=[one(mv(0,0)),one(mv(8,3)),one(mv(-8,0)),one(G(half)),one(G(shut))],o=mk(580*3,400*2),g=o.getContext('2d');let n=0;for(const c of cells){g.drawImage(await load('data:image/svg+xml;charset=utf-8,'+encodeURIComponent(c)),n%3*580,(n/3|0)*400,576,396);n++}g.drawImage(P,120,560,580,400,5*580%1740,400,576,396);await fetch('/save?name=_t1.jpg',{method:'POST',body:o.toDataURL('image/jpeg',.92)});
const t={};for(const k of ['skin','base','body','gems','white','iris','lash','half','shut'])t[k]=size(FACE[k]);t.strokes=L.length;return t
