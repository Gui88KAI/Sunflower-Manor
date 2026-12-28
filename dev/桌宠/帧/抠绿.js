/* 纯绿底的画抠成透明。两个估法取大的：绿比红蓝高出多少（人和裂隙本体）；红色亮了多少（底的红是 0，金白的光晕靠它才有软边） */
const BG=[0,160,66];
const keyGreen=c=>{const g=c.getContext('2d',{willReadFrequently:true}),w=c.width,h=c.height,im=g.getImageData(0,0,w,h),d=im.data;const full=BG[1]-Math.max(BG[0],BG[2]),al=new Float32Array(w*h);
 for(let i=0,p=0;i<d.length;i+=4,p++){const r=d[i],gg=d[i+1],b=d[i+2],ex=gg-Math.max(r,b);let a=1-(ex-full*.10)/(full*.80);a=a<0?0:a>1?1:a;const glow=Math.max(0,Math.min(1,(r-14)/236));al[p]=Math.max(a,glow)}
 /* 视频的颜色是两格一个，半透明处抹匀一下，不起锯齿 */const sm=Float32Array.from(al);for(let y=1;y<h-1;y++)for(let x=1;x<w-1;x++){const p=y*w+x;if(al[p]<=0||al[p]>=1)continue;sm[p]=(al[p]*4+al[p-1]+al[p+1]+al[p-w]+al[p+w]+(al[p-w-1]+al[p-w+1]+al[p+w-1]+al[p+w+1])*.5)/10}
 for(let i=0,p=0;i<d.length;i+=4,p++){const a=sm[p];if(a<.07){d[i+3]=0;continue}if(a<.995){for(let k=0;k<3;k++)d[i+k]=Math.max(0,Math.min(255,(d[i+k]-(1-a)*BG[k])/a));const lim=(d[i]+d[i+2])/2+24;if(d[i+1]>lim)d[i+1]=lim;d[i+3]=Math.round(a*255)}else{d[i+3]=255;const m=Math.max(d[i],d[i+2]);if(d[i+1]>m&&d[i+1]-m<60)d[i+1]=m}}g.putImageData(im,0,0);return c};
