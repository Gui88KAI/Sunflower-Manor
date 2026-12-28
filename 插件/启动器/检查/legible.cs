// 字看不看得清：拿窗口自己的截图认出字，再拿叠好画的那张，量每个字周围的底有多亮，算对比度（越大越清楚，7 以上很清楚，4.5 勉强，3 以下费眼）。
// python 插件/启动器/检查/编.py legible 自己的截图.png 叠好的图.jpg …
using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Text;
static class T{
 static double L(double r,double g,double b){Func<double,double> f=v=>{v/=255;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);};return .2126*f(r)+.7152*f(g)+.0722*f(b);}
 static byte[] Px(string f,out int w,out int h){using(var b=new Bitmap(f))using(var c=b.Clone(new Rectangle(0,0,b.Width,b.Height),PixelFormat.Format32bppRgb)){w=b.Width;h=b.Height;return Sheet.Bytes(c);}}
 [STAThread]static int Main(string[] a){var log=new StringBuilder();try{int w,h,w2,h2;var own=Px(a[1],out w,out h);
  for(int k=2;k<a.Length;k++){var on=Px(a[k],out w2,out h2);if(w!=w2||h!=h2){log.AppendLine("大小不一样");continue;}
   foreach(var z in new[]{new[]{8,256},new[]{270,1254}}){var r=new List<double>();double rough=0;
    // 一格 24×18：里面有字的（有很亮的点，又不是一整片亮），取字的亮度和底的亮度
    for(int y=60;y<h-40;y+=18)for(int x=z[0];x<z[1]-24;x+=24){int lit=0,all=0;for(int j=0;j<18;j+=2)for(int i=0;i<24;i+=2){int p=((y+j)*w+x+i)*4;all++;if(own[p+1]>120)lit++;}if(lit<3||lit>all*.6)continue;
     var ink=new List<double>();var back=new List<double>();for(int j=0;j<18;j++)for(int i=0;i<24;i++){int p=((y+j)*w+x+i)*4;double l=L(on[p+2],on[p+1],on[p]);if(own[p+1]>150)ink.Add(l);else if(own[p+1]<40)back.Add(l);}if(ink.Count<6||back.Count<30)continue;ink.Sort();back.Sort();double t=ink[ink.Count/2],b=back[(int)(back.Count*.85)];rough+=(Math.Pow(back[back.Count*9/10],1/2.2)-Math.Pow(back[back.Count/10],1/2.2))*255;r.Add((t+.05)/(b+.05));}
    r.Sort();if(r.Count<5)continue;int bad=0,poor=0;foreach(var v in r){if(v<4.5)poor++;if(v<3)bad++;}log.AppendLine(Path.GetFileName(a[k])+(z[0]<100?"  侧栏":"  正文")+"  "+r.Count+" 处字  一般 "+r[r.Count/2].ToString("0.0")+"  最差的一成 "+r[r.Count/10].ToString("0.0")+"  最差 "+r[0].ToString("0.0")+"  低于4.5的 "+(100.0*poor/r.Count).ToString("0")+"%  低于3的 "+(100.0*bad/r.Count).ToString("0")+"%  底的起伏 "+(rough/r.Count).ToString("0.0"));}
  }}catch(Exception x){log.AppendLine(x.ToString());}File.WriteAllText(Path.Combine(a[0],"legible.txt"),log.ToString(),new UTF8Encoding(false));return 0;}}
