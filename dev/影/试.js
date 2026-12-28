/* 比一比：成品里的高清站姿、视频直接放大、视频保边放大加锐化。P=[片名, 第几秒, 看哪一块(场景 x,y,宽,高), 放大几倍看] */
const [clip,sec,B,zoom,out]=P,z=.72*zoom;const mk=(w,h)=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c};
const im=new Image();im.src='/dev/%E5%BD%B1/%E7%AB%99%E5%A7%BF.webp';await im.decode();
const v=document.createElement('video');v.muted=true;v.src=URL.createObjectURL(await (await fetch('/dev/%E5%BD%B1/%E5%8E%9F/'+encodeURIComponent(clip)+'.mp4')).blob());await new Promise(r=>v.onloadeddata=r);await new Promise(r=>{v.onseeked=r;v.currentTime=sec});await new Promise(r=>setTimeout(r,60));
const AT=[379.8,-266.4,1193,2121],G=[266.5,155.8,1216.9,1549.8],W=Math.round(B[2]*z),H=Math.round(B[3]*z),c=mk(W,H),gl=c.getContext('webgl2',{premultipliedAlpha:true,preserveDrawingBuffer:true});
const VS=`#version 300 es
void main(){vec2 p=vec2(gl_VertexID&1,gl_VertexID>>1);gl_Position=vec4(p*2.-1.,0.,1.);}`;
const EASU=`#version 300 es
precision highp float;uniform sampler2D s;uniform vec4 uBox,uAt;uniform vec2 uRes;uniform float uMode;out vec4 o;
void tap(inout vec3 C,inout float W,vec2 off,vec2 d,vec2 l,float lob,float clp,vec3 c){vec2 v=vec2(dot(off,d),dot(off,vec2(-d.y,d.x)))*l;float q=min(dot(v,v),clp),b=.4*q-1.,a=lob*q-1.;b*=b;a*=a;b=1.5625*b-.5625;float w=a*b;C+=c*w;W+=w;}
void edge(inout vec2 dir,inout float len,float w,float A,float B,float C,float D,float E){float x=D-B,m=max(abs(D-C),abs(C-B)),l=clamp(abs(x)/max(m,1e-5),0.,1.);dir.x+=x*w;len+=l*l*w;float y=E-A;m=max(abs(E-C),abs(C-A));l=clamp(abs(y)/max(m,1e-5),0.,1.);dir.y+=y*w;len+=l*l*w;}
float L(vec3 c){return c.r*.5+c.g+c.b*.5;}
void main(){vec2 p=uBox.xy+vec2(gl_FragCoord.x,uRes.y-gl_FragCoord.y)/uRes*uBox.zw,h=(p-uAt.xy)/uAt.zw,n=vec2(textureSize(s,0));if(uMode<.5){o=vec4(texture(s,h).rgb,1.);return;}
 vec2 pp=h*n-.5,fp=floor(pp);pp-=fp;ivec2 i=ivec2(fp);
#define T(x,y) texelFetch(s,clamp(i+ivec2(x,y),ivec2(0),ivec2(n)-1),0).rgb
 vec3 b=T(0,-1),c=T(1,-1),e=T(-1,0),f=T(0,0),g=T(1,0),H=T(2,0),I=T(-1,1),j=T(0,1),k=T(1,1),l=T(2,1),N=T(0,2),O=T(1,2);
 vec2 dir=vec2(0.);float len=0.;edge(dir,len,(1.-pp.x)*(1.-pp.y),L(b),L(e),L(f),L(g),L(j));edge(dir,len,pp.x*(1.-pp.y),L(c),L(f),L(g),L(H),L(k));edge(dir,len,(1.-pp.x)*pp.y,L(f),L(I),L(j),L(k),L(N));edge(dir,len,pp.x*pp.y,L(g),L(j),L(k),L(l),L(O));
 float r=dot(dir,dir);dir=r<3.05e-5?vec2(1.,0.):dir/sqrt(r);len*=.5;len*=len;float st=1./max(abs(dir.x),abs(dir.y));vec2 l2=vec2(1.+(st-1.)*len,1.-.5*len);float lob=.5-.29*len,clp=1./lob;
 vec3 C=vec3(0.);float W=0.;tap(C,W,vec2(0,-1)-pp,dir,l2,lob,clp,b);tap(C,W,vec2(1,-1)-pp,dir,l2,lob,clp,c);tap(C,W,vec2(-1,1)-pp,dir,l2,lob,clp,I);tap(C,W,vec2(0,1)-pp,dir,l2,lob,clp,j);tap(C,W,-pp,dir,l2,lob,clp,f);tap(C,W,vec2(-1,0)-pp,dir,l2,lob,clp,e);tap(C,W,vec2(1,1)-pp,dir,l2,lob,clp,k);tap(C,W,vec2(2,1)-pp,dir,l2,lob,clp,l);tap(C,W,vec2(2,0)-pp,dir,l2,lob,clp,H);tap(C,W,vec2(1,0)-pp,dir,l2,lob,clp,g);tap(C,W,vec2(1,2)-pp,dir,l2,lob,clp,O);tap(C,W,vec2(0,2)-pp,dir,l2,lob,clp,N);
 o=vec4(clamp(C/W,min(min(f,g),min(j,k)),max(max(f,g),max(j,k))),1.);}`;
const KEY=`#version 300 es
precision highp float;uniform sampler2D s;uniform float uSharp;uniform vec3 uBlue;out vec4 o;
void main(){ivec2 i=ivec2(gl_FragCoord.xy),n=textureSize(s,0)-1;
#define T(x,y) texelFetch(s,clamp(i+ivec2(x,y),ivec2(0),n),0).rgb
 vec3 b=T(0,-1),d=T(-1,0),e=T(0,0),f=T(1,0),h=T(0,1),mn=min(min(b,d),min(f,h)),mx=max(max(b,d),max(f,h));
 vec3 hi=min(mn,e)/(4.*mx+1e-4),ha=(1.-max(mx,e))/(4.*mn-4.),lb=max(-hi,ha);float lobe=max(-.1875,min(max(lb.r,max(lb.g,lb.b)),0.))*uSharp;
 vec3 c=clamp((lobe*(b+d+f+h)+e)/(4.*lobe+1.),0.,1.);
 float K=uBlue.b-max(uBlue.r,uBlue.g),q=c.b-max(c.r,c.g);float a=1.-smoothstep(0.,1.,clamp((q-.03)/(K*.94-.03),0.,1.))*1.;a=1.-clamp((q-.035)/(K*.93-.035),0.,1.);
 vec3 p=max(c-(1.-a)*uBlue,0.);p.b=min(p.b,max(p.r,p.g)*1.06+.01);p=min(p,vec3(a));o=vec4(p,a);}`;
const prog=(f)=>{const p=gl.createProgram();for(const [t,x] of [[gl.VERTEX_SHADER,VS],[gl.FRAGMENT_SHADER,f]]){const q=gl.createShader(t);gl.shaderSource(q,x);gl.compileShader(q);if(!gl.getShaderParameter(q,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(q));gl.attachShader(p,q)}gl.linkProgram(p);return p};
const tex=(w,h,src)=>{const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);for(const [a,b] of [[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE],[gl.TEXTURE_MIN_FILTER,gl.LINEAR],[gl.TEXTURE_MAG_FILTER,gl.LINEAR]])gl.texParameteri(gl.TEXTURE_2D,a,b);if(src)gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,src);else gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA8,w,h,0,gl.RGBA,gl.UNSIGNED_BYTE,null);return t};
const A=prog(EASU),K=prog(KEY),V=tex(0,0,v),M=tex(W,H),fb=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,fb);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,M,0);
const g0=mk(8,8).getContext('2d');g0.drawImage(v,0,0,60,60,0,0,8,8);const bl=g0.getImageData(2,2,1,1).data,blue=[bl[0]/255,bl[1]/255,bl[2]/255];
const shot=(mode,sharp)=>{gl.viewport(0,0,W,H);gl.bindFramebuffer(gl.FRAMEBUFFER,fb);gl.useProgram(A);gl.bindTexture(gl.TEXTURE_2D,V);const u=n=>gl.getUniformLocation(A,n);gl.uniform4f(u('uBox'),...B);gl.uniform4f(u('uAt'),...AT);gl.uniform2f(u('uRes'),W,H);gl.uniform1f(u('uMode'),mode);gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
 gl.bindFramebuffer(gl.FRAMEBUFFER,null);gl.useProgram(K);gl.bindTexture(gl.TEXTURE_2D,M);gl.uniform1f(gl.getUniformLocation(K,'uSharp'),sharp);gl.uniform3f(gl.getUniformLocation(K,'uBlue'),...blue);gl.clearColor(0,0,0,0);gl.clear(gl.COLOR_BUFFER_BIT);gl.drawArrays(gl.TRIANGLE_STRIP,0,4);const r=mk(W,H);r.getContext('2d').drawImage(c,0,0);return r};
/* 着色器里 y 朝下画进中间图，再原样读出来，所以这里翻一次 */
const still=mk(W,H),sg=still.getContext('2d');sg.imageSmoothingQuality='high';sg.drawImage(im,(G[0]-B[0])*z,(G[1]-B[1])*z,G[2]*z,G[3]*z);
const list=[still,shot(0,0),shot(1,.0),shot(1,.85)],o=mk(W*4+12,H),q=o.getContext('2d');const bg=q.createLinearGradient(0,0,0,H);bg.addColorStop(0,'#8fb7dc');bg.addColorStop(1,'#cfd3d6');q.fillStyle=bg;q.fillRect(0,0,o.width,H);list.forEach((x,i)=>q.drawImage(x,i*(W+4),0));
await fetch('/save?name='+out,{method:'POST',body:o.toDataURL('image/jpeg',.94)});return [W,H,blue.map(x=>x*255)]
