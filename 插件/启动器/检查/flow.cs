// 从线稿算出每条线在哪一点往哪个方向走：画/flow.png。描线的金边跟着鼠标流的时候要用它。线稿换过就重跑：python 插件/启动器/检查/编.py flow
// 绿、蓝是方向（两倍角的余弦、正弦，这样首尾相接不跳），红空着
using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.IO;using System.Text;using System.Threading.Tasks;
static class T{
 const int W=744,H=992,N=W*H;
 static float[] Blur(float[] a,float s){int r=(int)Math.Ceiling(s*3);var k=new float[2*r+1];float sum=0;for(int i=-r;i<=r;i++){k[i+r]=(float)Math.Exp(-i*i/(2*s*s));sum+=k[i+r];}for(int i=0;i<k.Length;i++)k[i]/=sum;var b=new float[N];var c=new float[N];Parallel.For(0,H,y=>{for(int x=0;x<W;x++){float v=0;for(int i=-r;i<=r;i++)v+=a[y*W+Math.Max(0,Math.Min(W-1,x+i))]*k[i+r];b[y*W+x]=v;}});Parallel.For(0,H,y=>{for(int x=0;x<W;x++){float v=0;for(int i=-r;i<=r;i++)v+=b[Math.Max(0,Math.Min(H-1,y+i))*W+x]*k[i+r];c[y*W+x]=v;}});return c;}
 static byte B(double v){return(byte)Math.Max(0,Math.Min(255,v*255+.5));}
 static void Save(string name,Func<int,Color> f,bool jpg){using(var b=new Bitmap(W,H,PixelFormat.Format24bppRgb)){var d=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);var r=new byte[d.Stride*H];for(int i=0;i<N;i++){var c=f(i);int j=i/W*d.Stride+i%W*3;r[j]=c.B;r[j+1]=c.G;r[j+2]=c.R;}System.Runtime.InteropServices.Marshal.Copy(r,0,d.Scan0,r.Length);b.UnlockBits(d);b.Save(name,jpg?ImageFormat.Jpeg:ImageFormat.Png);}}
 static int Main(string[] a){var log=new StringBuilder();try{
  string art=a.Length>1?a[1]:Path.Combine(a[0],"..","..","插件","启动器","画");if(!File.Exists(Path.Combine(art,"light.png")))throw new Exception("没有 "+art);var ink=new float[N];
  using(var i=Image.FromFile(Path.Combine(art,"light.png")))using(var b=new Bitmap(W,H,PixelFormat.Format32bppRgb)){using(var g=Graphics.FromImage(b))using(var t=new ImageAttributes()){t.SetWrapMode(WrapMode.TileFlipXY);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(i,new Rectangle(0,0,W,H),0,0,i.Width,i.Height,GraphicsUnit.Pixel,t);}var d=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);var p=new byte[N*4];System.Runtime.InteropServices.Marshal.Copy(d.Scan0,p,0,p.Length);b.UnlockBits(d);for(int k=0;k<N;k++)ink[k]=p[k*4+2]/255f;}
  var q=Blur(ink,.9f);float[][] m={new float[N],new float[N],new float[N]};for(int y=1;y<H-1;y++)for(int x=1;x<W-1;x++){int i=y*W+x;float gx=q[i+1]-q[i-1]+.5f*(q[i+1-W]-q[i-1-W]+q[i+1+W]-q[i-1+W]),gy=q[i+W]-q[i-W]+.5f*(q[i+W-1]-q[i-W-1]+q[i+W+1]-q[i-W+1]);m[0][i]=gx*gx;m[1][i]=gy*gy;m[2][i]=gx*gy;}
  // 线上取细的，线外面、交叉的地方慢慢换成粗的
  float[] cs=new float[N],sn=new float[N];foreach(var lv in new[]{new[]{2.4f,1f},new[]{6f,.12f},new[]{16f,.02f},new[]{44f,.004f}}){var g=new float[3][];for(int k=0;k<3;k++)g[k]=Blur(m[k],lv[0]);for(int i=0;i<N;i++){double c2=g[1][i]-g[0][i],s2=-2*g[2][i],e=g[0][i]+g[1][i]+1e-9,l=Math.Sqrt(c2*c2+s2*s2),co=l/e,w=lv[1]*co*co*Math.Min(1,e/2e-5);l+=1e-12;cs[i]+=(float)(w*c2/l);sn[i]+=(float)(w*s2/l);}}
  for(int n=0;n<2;n++){for(int i=0;i<N;i++){float l=(float)Math.Sqrt(cs[i]*cs[i]+sn[i]*sn[i]);if(l<1e-9f){cs[i]=-1;sn[i]=0;}else{cs[i]/=l;sn[i]/=l;}}if(n==0){cs=Blur(cs,1.4f);sn=Blur(sn,1.4f);}}
  var to=Path.Combine(art,"flow.png");Save(to,i=>Color.FromArgb(0,B(cs[i]*.5+.5),B(sn[i]*.5+.5)),false);
  Save(Path.Combine(a[0],"flow_看.jpg"),i=>{double t=Math.Atan2(sn[i],cs[i])/Math.PI*.5+.5,v=.15+.85*Math.Min(1,ink[i]*1.6);return Color.FromArgb(B((.5+.5*Math.Cos(6.283*t))*v),B((.5+.5*Math.Cos(6.283*(t-.333)))*v),B((.5+.5*Math.Cos(6.283*(t-.667)))*v));},true);
  log.AppendLine("写好了 "+Path.GetFullPath(to)+" "+new FileInfo(to).Length/1024+" KB");
 }catch(Exception x){log.AppendLine(x.ToString());}File.WriteAllText(Path.Combine(a[0],"flow.txt"),log.ToString(),new UTF8Encoding(false));return 0;}}
