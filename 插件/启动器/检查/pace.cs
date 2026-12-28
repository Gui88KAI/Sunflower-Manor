// 量一量画得匀不匀：一扇垫在最底下的空窗口，真的让显卡一格一格画，记每一格隔了多久。python 插件/启动器/检查/编.py pace [截图]
// 平时：没人碰；看窗口：旁边每 0.5 秒抄一眼真的 Claude 窗口；动着：光和眼睛一直在动；改大小：每 60 毫秒变一次高
using System;using System.Collections.Generic;using System.Diagnostics;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Runtime.InteropServices;using System.Text;using System.Threading;using System.Windows.Forms;
static class T{
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint how);
 static StringBuilder log=new StringBuilder();static void Say(string s){lock(log)log.AppendLine(s);}
 static List<double> at=new List<double>();static Stopwatch sw=Stopwatch.StartNew();
 static TimeSpan spent;static void Sum(string name){var cpu=Process.GetCurrentProcess().TotalProcessorTime;double used=(cpu-spent).TotalMilliseconds;spent=cpu;List<double> v;lock(at){v=new List<double>(at);at.Clear();}var g=new List<double>();for(int i=3;i<v.Count;i++)g.Add(v[i]-v[i-1]);if(g.Count<5){Say(name+" 没几格 "+v.Count);return;}double sum=0;foreach(var x in g)sum+=x;double avg=sum/g.Count,dev=0;foreach(var x in g)dev+=(x-avg)*(x-avg);dev=Math.Sqrt(dev/g.Count);var s=new List<double>(g);s.Sort();double mid=s[s.Count/2];int late=0;foreach(var x in g)if(x>mid*1.6)late++;
  Say(name.PadRight(6)+" 一秒 "+(1000/avg).ToString("0.0")+" 格  中间 "+mid.ToString("0.0")+"  参差 "+dev.ToString("0.0")+"  九成五 "+s[(int)(s.Count*.95)].ToString("0.0")+"  最慢 "+s[s.Count-1].ToString("0.0")+" 毫秒  掉格 "+late+"/"+g.Count+"  占一个核 "+(used/sum*100).ToString("0.0")+"%");}
 [STAThread]static int Main(string[] a){Win.SetProcessDPIAware();try{
  var pane=new Pane("test");Win.SetWindowPos(pane.Handle,new IntPtr(1),0,48,1260,1250,0x50);
  IntPtr app=IntPtr.Zero;long big=0;Win.EnumWindows((h,l)=>{Win.Box r;if(Win.IsWindowVisible(h)&&!Win.IsIconic(h)&&Win.PathOf(Win.Pid(h)).IndexOf("\\WindowsApps\\Claude_",StringComparison.OrdinalIgnoreCase)>=0&&Win.GetWindowRect(h,out r)){long s=(r.R-r.L)*(long)(r.B-r.T);if(s>big){big=s;app=h;}}return true;},IntPtr.Zero);
  int turn_=0;Func<int,byte[]> words=h=>{turn_++;var v=new byte[106*(h/12+1)];for(int i=0;i<v.Length;i++)v[i]=(byte)((i/106+turn_)%9<5&&i%106>37?255:0);return v;};
  Func<int,float,Scene> make=(h,dim)=>new Scene{On=true,W=1260,H=h,L=0,T=0,Full=2558,Edge=266,Floor=new[]{21,12,11},Ground=new[]{24,15,14},Column=444,Dim=dim,Across=106,Down=h/12+1,Words=words(h)};
  bool still=true;Face.Hand=film=>still?new[]{500,400}:new[]{(int)(600+500*Math.Sin(film*2.1)),(int)(600+480*Math.Sin(film*1.7))};
  Face.Peek=(c,v,film)=>{lock(at)at.Add(sw.Elapsed.TotalMilliseconds);};
  var f=new Face(pane.Handle,Say);f.Show(make(1250,1));for(int i=0;i<400&&!f.IsUp&&!f.Failed;i++)Thread.Sleep(10);Say("头一格 "+sw.ElapsedMilliseconds+" 毫秒");Thread.Sleep(3500);lock(at)at.Clear();spent=Process.GetCurrentProcess().TotalProcessorTime;
  Action<int> wait=ms=>{for(long z=sw.ElapsedMilliseconds+ms;sw.ElapsedMilliseconds<z;){Application.DoEvents();Thread.Sleep(5);}};
  wait(8000);Sum("平时");
  bool on=true;var looks=new Thread(()=>{var b=new Bitmap(1268,1258,PixelFormat.Format32bppRgb);while(on){using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();PrintWindow(app,dc,2);g.ReleaseHdc(dc);}Thread.Sleep(470);}});looks.Start();wait(8000);Sum("看窗口");on=false;looks.Join();
  spent=Process.GetCurrentProcess().TotalProcessorTime;still=false;for(int i=0;i<14;i++){f.Show(make(1250,1));wait(500);}Sum("动着");
  for(int i=0;i<50;i++){f.Show(make(1250-i*4,1));wait(60);}Sum("改大小");
  f.Dispose();pane.Dispose();}catch(Exception x){Say(x.ToString());}File.WriteAllText(Path.Combine(a[0],"pace.txt"),log.ToString(),new UTF8Encoding(false));return 0;}}
