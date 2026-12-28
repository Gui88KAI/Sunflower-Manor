/* 关键画（al_名字.png）和主机补出来的中间帧，抠掉蓝底，缩到人高 660 像素，装成一个 reel.bin。KEYS=[名字…]；PAIRS=[[父,子]…] 按补帧时的顺序；STEPS 倍数；VIDEO 视频地址（没有就 null） */
const SC=660/870,PW=Math.round(HALF[0]*SC),PH=Math.round(HALF[1]*SC),FEET=[Math.round(438*SC),Math.round(1090*SC)],FIG=660;
const chunks=[],int32=v=>{const a=new Uint8Array(4);new DataView(a.buffer).setInt32(0,v,true);chunks.push(a)},int16=v=>{const a=new Uint8Array(2);new DataView(a.buffer).setInt16(0,v,true);chunks.push(a)};
const deflate=async u=>new Uint8Array(await new Response(new Blob([u]).stream().pipeThrough(new CompressionStream('deflate-raw'))).arrayBuffer());
let count=0;
const emit=async(name,c)=>{keyIt(c);const s=scaled(c,PW,PH),g=s.getContext('2d',{willReadFrequently:true}),d=g.getImageData(0,0,PW,PH).data;let l=PW,r=0,t=PH,b=0;for(let y=0;y<PH;y++)for(let x=0;x<PW;x++)if(d[(y*PW+x)*4+3]>6){l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y)}l=Math.max(0,l-2);t=Math.max(0,t-2);r=Math.min(PW-1,r+2);b=Math.min(PH-1,b+2);const w=r-l+1,h=b-t+1;
 const col=mk(w,h),cg=col.getContext('2d');cg.fillStyle='#000';cg.fillRect(0,0,w,h);cg.drawImage(s,l,t,w,h,0,0,w,h);const jpg=new Uint8Array(await (await new Promise(res=>col.toBlob(res,'image/jpeg',.93))).arrayBuffer());
 const al=new Uint8Array(w*h);for(let y=0;y<h;y++)for(let x=0;x<w;x++)al[y*w+x]=d[((y+t)*PW+x+l)*4+3];const z=await deflate(al);
 const nm=new TextEncoder().encode(name);chunks.push(new Uint8Array([nm.length]),nm);int16(l);int16(t);int16(w);int16(h);int32(jpg.length);chunks.push(jpg);int32(z.length);chunks.push(z);count++};
for(const k of KEYS){const c=await canvasOf(D+'al_'+encodeURIComponent(k)+'.png');await emit(k,scaled(c,HALF[0],HALF[1]))}
if(VIDEO){const list=[],names=[];PAIRS.forEach(([p,c,keep],n)=>{for(const k of keep){list.push(n*2*STEPS+k);names.push(p+'-'+c+'/'+k)}});const fs=await frames(VIDEO,list,2*STEPS);for(let i=0;i<fs.length;i++){await emit(names[i],fs[i])}}
const head=[new TextEncoder().encode('C1RL')];const H32=v=>{const a=new Uint8Array(4);new DataView(a.buffer).setInt32(0,v,true);head.push(a)};H32(STEPS);H32(FEET[0]);H32(FEET[1]);H32(FIG);H32(count);
const blob=new Blob([...head,...chunks]);await fetch('/save?name=reel.bin',{method:'POST',body:await new Promise(r=>{const f=new FileReader();f.onload=()=>r(f.result);f.readAsDataURL(blob)})});return [count,blob.size]
