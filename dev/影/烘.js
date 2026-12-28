/* 一段视频 → 一小片。前面要接上 库.js 和一行 const C={name,base:[x,y,k],cuts:[[起,止],…秒],rev,box,…} */
const V0=`#version 300 es
void main(){vec2 p=vec2(gl_VertexID&1,gl_VertexID>>1);gl_Position=vec4(p*2.-1.,0.,1.);}`;
const HEAD=`#version 300 es
precision highp float;precision highp int;out vec4 o;`;
/* 一：YUV → 前景颜色 + 透明度。她身上全是暖色和黑白灰，蓝底掺了多少可以直接算出来：
   把颜色写成 前景×a + 蓝×b，暖色的 G 大约是 R−.7(R−B)，代进去只剩 b 一个未知数。颜色那两层只有一半分辨率，照着明暗的边把它收紧 */
const KEY=HEAD+`uniform sampler2D uY,uU,uV,uMask;uniform vec3 uBlue;uniform ivec4 uBox;uniform float uWarm;
float Yat(ivec2 p){return texelFetch(uY,clamp(p,ivec2(0),textureSize(uY,0)-1),0).r;}
void main(){ivec2 p=ivec2(gl_FragCoord.xy)+uBox.xy;float y=Yat(p);
 vec2 cs=vec2(textureSize(uU,0)),q=vec2(float(p.x)*.5,float(p.y)*.5-.25),f0=floor(q);vec2 fr=q-f0;float W=0.;vec2 uv=vec2(0.);
 for(int j=0;j<2;j++)for(int i=0;i<2;i++){ivec2 c=ivec2(f0)+ivec2(i,j);c=clamp(c,ivec2(0),ivec2(cs)-1);float yc=(Yat(c*2)+Yat(c*2+ivec2(1,0))+Yat(c*2+ivec2(0,1))+Yat(c*2+ivec2(1,1)))*.25,d=(y-yc)/.09;float w=((i==0?1.-fr.x:fr.x)*(j==0?1.-fr.y:fr.y)+.02)*(exp(-d*d)+.03);W+=w;uv+=w*vec2(texelFetch(uU,c,0).r,texelFetch(uV,c,0).r);}
 uv=uv/W-128./255.;float l=(y-16./255.)*1.164384;vec3 c=clamp(vec3(l+1.596027*uv.y,l-.391762*uv.x-.812968*uv.y,l+2.017232*uv.x),0.,1.);
 float t=uWarm,den=uBlue.g-(1.-t)*uBlue.r-t*uBlue.b,b=clamp((c.g-(1.-t)*c.r-t*c.b)/den,0.,1.);
 float a=1.-smoothstep(0.,1.,clamp((b-.07)/.86,0.,1.));a=mix(1.-clamp((b-.07)/.86,0.,1.),a,.5);
 vec3 F=a>.04?clamp((c-b*uBlue)/max(1.-b,.05),0.,1.):vec3(0.);F.b=min(F.b,max(F.g,F.r*.62)*1.03+.012);
 float m=texture(uMask,(vec2(p)+.5)/vec2(textureSize(uY,0))).r;a*=smoothstep(.25,.7,m);{float W=float(textureSize(uY,0).x)-1.;a*=smoothstep(.5,3.5,float(p.x))*smoothstep(.5,3.5,W-float(p.x));}      /* 裙摆偶尔甩出画面边：软软地收掉，不留一道直边 */
 if(a<.02)a=0.;
 o=vec4(F,a);}`;
/* 只信里面的颜色：边上半透明的地方颜色不准，从里面往外铺。深色的描边只有一个像素宽：颜色跟着里面，明暗用它自己的 */
const TRUST=HEAD+`uniform sampler2D s;void main(){vec4 c=texelFetch(s,ivec2(gl_FragCoord.xy),0);float w=smoothstep(.6,.97,c.a);o=vec4(c.rgb*w,w);}`;
/* 二：颜色往外铺开（边上不发蓝不发黑），再对颜色；三：左半颜色、右半透明度，写成 Y、U、V */
const FILL=HEAD+`uniform sampler2D s,k;uniform mat3 uM;uniform vec3 uAdd;void main(){vec2 n=vec2(textureSize(s,0)),u=gl_FragCoord.xy/n;vec4 c=texelFetch(s,ivec2(gl_FragCoord.xy),0);float rem=1.-c.a;for(int l=1;l<9;l++){if(rem<.004)break;vec4 q=textureLod(s,u,float(l));c+=rem*q;rem*=1.-q.a;}vec3 F=c.a>.001?c.rgb/c.a:vec3(.5),W=vec3(.3,.59,.11);vec4 e=texelFetch(k,ivec2(gl_FragCoord.xy),0);if(e.a>.1&&e.a<.97)F*=mix(1.,clamp(dot(e.rgb,W)/max(dot(F,W),.03),.20,1.),smoothstep(.10,.40,e.a));o=vec4(clamp(uM*F+uAdd,0.,1.),e.a);}`;
/* 前后各看一格：几乎没变的地方取平均，把视频自带的沸腾噪点压掉，省一半多的大小，线条也更稳；动着的地方不碰 */
const CALM=HEAD+`uniform sampler2D a,s,b;uniform float uK;vec4 one(sampler2D t,ivec2 p){vec4 c=vec4(0.);for(int j=-1;j<2;j++)for(int i=-1;i<2;i++)c+=texelFetch(t,clamp(p+ivec2(i,j),ivec2(0),textureSize(t,0)-1),0);return c/9.;}
void main(){ivec2 p=ivec2(gl_FragCoord.xy);vec4 c=texelFetch(s,p,0),m=one(s,p),A=texelFetch(a,p,0),B=texelFetch(b,p,0);float da=max(length((A-c).rgb)*.6,abs(A.a-c.a)),db=max(length((B-c).rgb)*.6,abs(B.a-c.a));da=max(da,length((one(a,p)-m).rgb)*2.2);db=max(db,length((one(b,p)-m).rgb)*2.2);
 float wa=uK*exp(-da*da/.0011),wb=uK*exp(-db*db/.0011);o=(c+A*wa+B*wb)/(1.+wa+wb);}`;
const PACK=HEAD+`uniform sampler2D s;uniform ivec2 uN;uniform int uPlane;
vec3 at(ivec2 p){return p.x<uN.x?texelFetch(s,ivec2(p.x,p.y),0).rgb:vec3(texelFetch(s,ivec2(p.x-uN.x,p.y),0).a);}
void main(){ivec2 p=ivec2(gl_FragCoord.xy);if(uPlane==0){vec3 c=at(p);o=vec4(16./255.+dot(c,vec3(.182586,.614231,.062007)),0.,0.,1.);return;}
 vec3 c=vec3(0.);p*=2;for(int j=0;j<2;j++){c+=.5*at(p+ivec2(0,j))+.25*at(ivec2(p.x<uN.x?max(p.x-1,0):max(p.x-1,uN.x),p.y+j))+.25*at(ivec2(p.x<uN.x?min(p.x+1,uN.x-1):min(p.x+1,2*uN.x-1),p.y+j));}c*=.5;
 o=vec4(128./255.+(uPlane==1?dot(c,vec3(-.100644,-.338572,.439216)):dot(c,vec3(.439216,-.398942,-.040274))),0.,0.,1.);}`;
const SHOW=HEAD+`uniform sampler2D s;void main(){vec4 c=texelFetch(s,ivec2(gl_FragCoord.xy),0);o=c;}`;
function studio(w,h){const c=mk(8,8),gl=c.getContext('webgl2',{preserveDrawingBuffer:true,premultipliedAlpha:true});gl.disable(gl.DITHER);gl.pixelStorei(gl.UNPACK_ALIGNMENT,1);gl.pixelStorei(gl.PACK_ALIGNMENT,1);
 const prog=f=>{const p=gl.createProgram();for(const [t,x] of [[gl.VERTEX_SHADER,V0],[gl.FRAGMENT_SHADER,f]]){const q=gl.createShader(t);gl.shaderSource(q,x);gl.compileShader(q);if(!gl.getShaderParameter(q,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(q));gl.attachShader(p,q)}gl.linkProgram(p);const u={};return {p,u:n=>u[n]||(u[n]=gl.getUniformLocation(p,n))}};
 const tex=(w,h,fmt,mip)=>{const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);for(const [a,b] of [[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE],[gl.TEXTURE_MIN_FILTER,mip?gl.LINEAR_MIPMAP_LINEAR:gl.LINEAR],[gl.TEXTURE_MAG_FILTER,gl.LINEAR]])gl.texParameteri(gl.TEXTURE_2D,a,b);gl.texStorage2D(gl.TEXTURE_2D,mip?Math.floor(Math.log2(Math.max(w,h)))+1:1,fmt,w,h);return {t,w,h}};
 const put=(T,d)=>{gl.bindTexture(gl.TEXTURE_2D,T.t);gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,T.w,T.h,gl.RED,gl.UNSIGNED_BYTE,d)};
 const fbo=T=>{const f=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,T.t,0);T.f=f;return T};
 const run=(P,T,inputs,set)=>{gl.useProgram(P.p);inputs.forEach(([n,x],i)=>{gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(gl.TEXTURE_2D,x.t);gl.uniform1i(P.u(n),i)});set&&set(P.u);gl.bindFramebuffer(gl.FRAMEBUFFER,T.f);gl.viewport(0,0,T.w,T.h);gl.drawArrays(gl.TRIANGLE_STRIP,0,4);gl.activeTexture(gl.TEXTURE0)};
 const read=(T,rgba)=>{gl.bindFramebuffer(gl.FRAMEBUFFER,T.f);const d=new Uint8Array(T.w*T.h*(rgba?4:1));if(rgba)gl.readPixels(0,0,T.w,T.h,gl.RGBA,gl.UNSIGNED_BYTE,d);else gl.readPixels(0,0,T.w,T.h,gl.RED,gl.UNSIGNED_BYTE,d);return d};
 return {c,gl,prog,tex,put,fbo,run,read}}
/** 蓝底到底是什么颜色：四个角上取中位数 */
function blueOf(p){const u=[],v=[],y=[];for(let j=8;j<60;j+=4)for(let i=8;i<p.w-8;i+=8){y.push(p.Y[j*p.w+i]);u.push(p.U[(j>>1)*p.cw+(i>>1)]);v.push(p.V[(j>>1)*p.cw+(i>>1)])}const m=a=>a.sort((x,y)=>x-y)[a.length>>1]/255,l=(m(y)-16/255)*1.164384,U=m(u)-128/255,W=m(v)-128/255;return [l+1.596027*W,l-.391762*U-.812968*W,l+2.017232*U].map(x=>Math.min(1,Math.max(0,x)))}
/** 只留身子那一大块，飘在外面的星标、灰尘、花瓣都不要。在四分之一大小上找 */
function bodyMask(p,blue){const w=p.cw>>1,h=p.ch>>1,a=new Uint8Array(w*h),t=.7,den=blue[1]-.3*blue[0]-.7*blue[2];for(let y=0;y<h;y++)for(let x=0;x<w;x++){let best=1;for(let j=0;j<2;j++)for(let i=0;i<2;i++){const c=(y*2+j)*p.cw+x*2+i,Y=(p.Y[(y*4+j*2)*p.w+x*4+i*2]/255-16/255)*1.164384,U=p.U[c]/255-128/255,V=p.V[c]/255-128/255,r=Y+1.596*V,g=Y-.3918*U-.813*V,b=Y+2.0172*U;best=Math.min(best,(g-.3*r-.7*b)/den)}a[y*w+x]=best<.72?1:0}
 const lab=new Int32Array(w*h),q=new Int32Array(w*h);let n=0,big=0,which=0;const parts=[null];for(let s=0;s<w*h;s++)if(a[s]&&!lab[s]){n++;let k=0,e=0,bx=[w,h,0,0];q[e++]=s;lab[s]=n;while(k<e){const i=q[k++],x=i%w,y=i/w|0;if(x<bx[0])bx[0]=x;if(y<bx[1])bx[1]=y;if(x>bx[2])bx[2]=x;if(y>bx[3])bx[3]=y;for(let v=-1;v<2;v++)for(let u=-1;u<2;u++){const X=x+u,Y=y+v;if(X<0||Y<0||X>=w||Y>=h)continue;const j=Y*w+X;if(a[j]&&!lab[j]){lab[j]=n;q[e++]=j}}}parts.push([e,bx]);if(e>big){big=e;which=n}}
 /* 跳起来时靴子和裙子隔着一条缝：够大、挨着身子、又不在右下角星标那块的，也留着 */const B0=parts[which]?parts[which][1]:[0,0,w,h],keep=parts.map((p,i)=>!!p&&(i===which||p[0]>=40&&p[1][0]>B0[0]-10&&p[1][2]<B0[2]+10&&p[1][1]>B0[1]-6&&p[1][3]<B0[3]+34&&!((p[1][0]+p[1][2])/2/w>.77&&(p[1][1]+p[1][3])/2/h>.87)))
 const o=new Uint8Array(w*h);for(let y=0;y<h;y++)for(let x=0;x<w;x++){let on=0;for(let v=-2;v<3&&!on;v++)for(let u=-2;u<3;u++){const X=x+u,Y=y+v;if(X>=0&&Y>=0&&X<w&&Y<h&&keep[lab[Y*w+X]]){on=1;break}}o[y*w+x]=on*255}let x0=w,x1=0,y0=h,y1=0;for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(keep[lab[y*w+x]]){if(x<x0)x0=x;if(x>x1)x1=x;if(y<y0)y0=y;if(y>y1)y1=y}return {w,h,o,box:[x0*4,y0*4,x1*4+4,y1*4+4]}}
