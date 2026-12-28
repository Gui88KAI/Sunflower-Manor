/* 拆 mp4、解码、抠蓝、压成小片。都在无头 Edge 里跑，不用装东西 */
const mk=(w,h)=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c};
const save=async(name,u)=>{if(!(typeof u==='string')){const f=new FileReader();u=await new Promise(r=>{f.onload=()=>r(f.result);f.readAsDataURL(u)})}await fetch('/save?name='+encodeURIComponent(name),{method:'POST',body:u})};
/** mp4 → 每一格在文件哪儿、什么时候显示 */
function demux(buf){const b=new DataView(buf),S=o=>String.fromCharCode(b.getUint8(o),b.getUint8(o+1),b.getUint8(o+2),b.getUint8(o+3)),tr=[];let cur=null;
 const walk=(o,e)=>{while(o<e-7){let n=b.getUint32(o),t=S(o+4),h=8;if(n===1){n=Number(b.getBigUint64(o+8));h=16}if(n<8)break;const p=o+h;
  if(t==='trak'){cur={};tr.push(cur)}
  if(/^(moov|trak|mdia|minf|stbl)$/.test(t))walk(p,o+n);
  else if(t==='mdhd')cur.ts=b.getUint32(p+(b.getUint8(p)?20:12));
  else if(t==='stsd'){cur.fmt=S(p+12);if(cur.fmt==='avc1'){cur.w=b.getUint16(p+8+8+24);cur.h=b.getUint16(p+8+8+26);let q=p+8+8+78,z=p+8+b.getUint32(p+8);while(q<z){const m=b.getUint32(q);if(S(q+4)==='avcC'){cur.desc=new Uint8Array(buf,q+8,m-8)}q+=m}}}
  else if(t==='stts'){cur.stts=[];for(let i=0,k=b.getUint32(p+4);i<k;i++)cur.stts.push([b.getUint32(p+8+i*8),b.getUint32(p+12+i*8)])}
  else if(t==='ctts'){cur.ctts=[];for(let i=0,k=b.getUint32(p+4);i<k;i++)cur.ctts.push([b.getUint32(p+8+i*8),b.getInt32(p+12+i*8)])}
  else if(t==='stss'){cur.stss=new Set;for(let i=0,k=b.getUint32(p+4);i<k;i++)cur.stss.add(b.getUint32(p+8+i*4)-1)}
  else if(t==='stsz'){const f=b.getUint32(p+4),k=b.getUint32(p+8);cur.sz=[];for(let i=0;i<k;i++)cur.sz.push(f||b.getUint32(p+12+i*4))}
  else if(t==='stsc'){cur.stsc=[];for(let i=0,k=b.getUint32(p+4);i<k;i++)cur.stsc.push([b.getUint32(p+8+i*12),b.getUint32(p+12+i*12)])}
  else if(t==='stco'){cur.co=[];for(let i=0,k=b.getUint32(p+4);i<k;i++)cur.co.push(b.getUint32(p+8+i*4))}
  else if(t==='co64'){cur.co=[];for(let i=0,k=b.getUint32(p+4);i<k;i++)cur.co.push(Number(b.getBigUint64(p+8+i*8)))}
  o+=n}};walk(0,buf.byteLength);const v=tr.find(x=>x.fmt==='avc1'),out=[];let i=0,dts=0,ci=0,cl=0,si=0,sl=v.stts[0][0];const ct=v.ctts;if(ct)cl=ct[0][0];
 v.co.forEach((off,c)=>{let k=0;for(const s of v.stsc)if(s[0]<=c+1)k=s[1];for(let j=0;j<k&&i<v.sz.length;j++,i++){while(!sl){si++;sl=v.stts[si][0]}while(ct&&!cl){ci++;cl=ct[ci][0]}out.push({off,size:v.sz[i],pts:dts+(ct?ct[ci][1]:0),key:!v.stss||v.stss.has(i)});dts+=v.stts[si][1];sl--;if(ct)cl--;off+=v.sz[i]}});
 const m=Math.min(...out.map(x=>x.pts));out.forEach(x=>x.t=Math.round((x.pts-m)/v.ts*1e6));return {w:v.w,h:v.h,desc:v.desc,list:out,n:out.length,buf,fps:Math.round(v.ts/v.stts[0][1])}}
const hex=x=>x.toString(16).padStart(2,'0');
/** 按显示顺序一格一格交给 each(frame, i)；each 用完要 close */
async function decode(m,each,want){const q=[],s=m.list.map(x=>x.t).sort((a,b)=>a-b),idx=new Map(s.map((t,i)=>[t,i]));let err=null,left=0;const d=new VideoDecoder({output:f=>q.push(f),error:e=>err=e});d.configure({codec:'avc1.'+hex(m.desc[1])+hex(m.desc[2])+hex(m.desc[3]),description:m.desc,codedWidth:m.w,codedHeight:m.h,hardwareAcceleration:'prefer-software'});
 const last=want?Math.max(...want):m.n-1;const take=async()=>{while(q.length){const f=q.shift(),i=idx.get(f.timestamp);if(!want||want.has(i))await each(f,i);else f.close();if(i>=last)left=1}};
 for(const x of m.list){if(err)throw err;d.decode(new EncodedVideoChunk({type:x.key?'key':'delta',timestamp:x.t,data:new Uint8Array(m.buf,x.off,x.size)}));while(d.decodeQueueSize>6||q.length>6){await take();await new Promise(r=>setTimeout(r,0))}if(left)break}
 if(!left)await d.flush();await take();d.close()}
const load=async u=>demux(await (await fetch(u)).arrayBuffer());
/** 一格的 Y、U、V 三张灰度 */
async function planes(f){const n=f.allocationSize(),b=new Uint8Array(n),L=await f.copyTo(b),w=f.codedWidth,h=f.codedHeight,r=f.visibleRect;const Y=new Uint8Array(r.width*r.height);for(let y=0;y<r.height;y++)Y.set(b.subarray(L[0].offset+y*L[0].stride,L[0].offset+y*L[0].stride+r.width),y*r.width);const cw=r.width>>1,ch=r.height>>1,U=new Uint8Array(cw*ch),V=new Uint8Array(cw*ch);
 if(f.format==='NV12'){for(let y=0;y<ch;y++)for(let x=0;x<cw;x++){const o=L[1].offset+y*L[1].stride+x*2;U[y*cw+x]=b[o];V[y*cw+x]=b[o+1]}}else for(let y=0;y<ch;y++){U.set(b.subarray(L[1].offset+y*L[1].stride,L[1].offset+y*L[1].stride+cw),y*cw);V.set(b.subarray(L[2].offset+y*L[2].stride,L[2].offset+y*L[2].stride+cw),y*cw)}return {w:r.width,h:r.height,cw,ch,Y,U,V,fmt:f.format,cs:f.colorSpace&&f.colorSpace.toJSON()}}
