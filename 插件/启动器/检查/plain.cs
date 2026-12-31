// 没有显卡时的老办法：画好一张、眨一下眼，叠在截图上存成 plain_*.jpg，不露面。python 插件/启动器/检查/编.py plain 截图.png
using System;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Runtime.InteropServices;using System.Text;using System.Diagnostics;
static class T{
 [STAThread]static int Main(string[] a){var log=new StringBuilder();try{
  using(var b=new Bitmap(a[1])){int m=b.Width>2560?8:0,full=b.Width-2*m,h=b.Height-2*m;byte[] px;using(var c=b.Clone(new Rectangle(m,m,full,h),PixelFormat.Format32bppRgb))px=Sheet.Bytes(c);int w=Math.Min((int)Math.Round(648*Place.S(h))-6,full);
   var mine=new byte[w*h*4];for(int y=0;y<h;y++)Buffer.BlockCopy(px,y*full*4,mine,y*w*4,w*4);var pg=Page.Look(mine,w,h,full,null,null);
   for(int y=0;y<h;y++)for(int x=267;x<w;x++){if(Array.Exists(pg.Slips,q=>x>=q.X&&x<q.X+q.W&&y>=q.Y&&y<q.Y+q.H))continue;int i=(y*full+x)*4;px[i]=21;px[i+1]=12;px[i+2]=11;}
   var p=new Plain();var s=new Scene{On=true,W=w,H=h,Edge=266,Column=900,Slips=pg.Slips};log.AppendLine("弹着 "+pg.Slips.Length);var t=Stopwatch.StartNew();p.Show(s);log.AppendLine("整张 "+t.ElapsedMilliseconds+" 毫秒");Save(px,p.Last,w,h,full,Path.Combine(a[0],"plain_rest.jpg"));
   p.Act("done");int worst=0,n=0;bool shut=false;t.Restart();while(t.ElapsedMilliseconds<900){var k=Stopwatch.StartNew();bool on=p.Step(0,true);if(on){n++;worst=Math.Max(worst,(int)k.ElapsedMilliseconds);}if(p.Lid==14&&!shut){shut=true;Save(px,p.Last,w,h,full,Path.Combine(a[0],"plain_shut.jpg"));}System.Threading.Thread.Sleep(5);}log.AppendLine("眨一下画了 "+n+" 格，最慢 "+worst+" 毫秒，闭上过 "+shut);p.Dispose();}
  }catch(Exception x){log.AppendLine(x.ToString());}File.WriteAllText(Path.Combine(a[0],"plain.txt"),log.ToString(),new UTF8Encoding(false));return 0;}
 static void Save(byte[] base_,byte[] add,int w,int h,int full,string name){using(var b=new Bitmap(full,h,PixelFormat.Format32bppRgb)){var o=(byte[])base_.Clone();for(int y=0;y<h;y++)for(int x=0;x<w;x++)for(int c=0;c<3;c++){int i=(y*full+x)*4+c;o[i]=(byte)Math.Min(255,o[i]+add[(y*w+x)*4+c]);}var d=b.LockBits(new Rectangle(0,0,full,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);Marshal.Copy(o,0,d.Scan0,o.Length);b.UnlockBits(d);b.Save(name,ImageFormat.Jpeg);}}
}
