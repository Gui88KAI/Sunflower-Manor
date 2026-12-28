// 掉格是谁的错：桌面自己多久合成一次、着色一格要多久、几种交画面的办法各有多匀。python 插件/启动器/检查/编.py bench
using System;using System.Collections.Generic;using System.Diagnostics;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Reflection;using System.Runtime.InteropServices;using System.Text;using System.Threading;using System.Windows.Forms;
static class T{
 [DllImport("dwmapi.dll")]static extern int DwmFlush();[DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint ms);
 static StringBuilder log=new StringBuilder();static void Say(string s){log.AppendLine(s);}static Stopwatch sw=Stopwatch.StartNew();
 static void Sum(string name,List<double> g){if(g.Count<4)return;g.RemoveRange(0,3);double sum=0;foreach(var x in g)sum+=x;double avg=sum/g.Count,dev=0;foreach(var x in g)dev+=(x-avg)*(x-avg);dev=Math.Sqrt(dev/g.Count);g.Sort();double mid=g[g.Count/2];int late=0;foreach(var x in g)if(x>mid*1.6)late++;Say(name+"：一秒 "+(1000/avg).ToString("0.0")+" 格 中间 "+mid.ToString("0.00")+" 参差 "+dev.ToString("0.0")+" 九成五 "+g[(int)(g.Count*.95)].ToString("0.0")+" 最慢 "+g[g.Count-1].ToString("0.0")+" 掉格 "+late+"/"+g.Count);}
 static void Run(string name,int ms,Action step){var g=new List<double>();double was=sw.Elapsed.TotalMilliseconds,end=was+ms;while(was<end){step();double n=sw.Elapsed.TotalMilliseconds;g.Add(n-was);was=n;}Sum(name,g);}
 [STAThread]static int Main(string[] a){Win.SetProcessDPIAware();try{
  Run("桌面自己合成（没有我们）",2500,()=>DwmFlush());
  var hlsl=(string)typeof(Face).GetField("Hlsl",BindingFlags.NonPublic|BindingFlags.Static).GetRawConstantValue();
  var pane=new Pane("test");Win.SetWindowPos(pane.Handle,new IntPtr(1),0,48,1260,1250,0x50);
  using(var c=new Card()){c.Seat(pane.Handle,1260,1250);double t0=sw.Elapsed.TotalMilliseconds;Card.Tex none=c.Make(1,1,4,false),all=c.Make(1,1,1,false);c.Fill(none,new byte[4]);c.Fill(all,new byte[]{255});Card.Tex lids,light,face;using(var b=Face.Art("lids"))lids=c.Load(b,false);using(var b=Face.Art("light"))light=c.Load(b,false);double t1=sw.Elapsed.TotalMilliseconds;using(var b=Face.Fit(1266,1688))face=c.Load(b,false);double t2=sw.Elapsed.TotalMilliseconds;c.Setup(hlsl,new[]{face,lids,light,all,none},76);double t3=sw.Elapsed.TotalMilliseconds;Say("装眼皮和线稿 "+(t1-t0).ToString("0")+"  缩原画 "+(t2-t1).ToString("0")+"  编着色 "+(t3-t2).ToString("0")+" 毫秒");
   var v=new float[76];Action<int,float[]> put=(i,f)=>Array.Copy(f,0,v,i,f.Length);put(0,new[]{-5f,-200f,1266f,1688f});put(4,Face.Eye);put(8,Face.LidAt);put(12,Face.Knot);put(16,new[]{0f,0,0,1});put(20,new[]{0f,1,.3f,.36f});put(24,new[]{0f,1,-9,0});put(28,new[]{266f,444,234,0});put(32,new[]{.3f,.34f,1,0});put(36,new[]{1260f,1250,130,1});put(40,new[]{1f,1,1,0});put(44,new[]{1f,1,14,0});
   int n=0;Action<int> paint=w=>{v[20]=n++*.016f;c.Paint(v,w);};
   Run("不等屏幕，能多快就多快",1500,()=>paint(0));
   Run("现在的办法：等一格",4000,()=>paint(1));
   Run("现在的办法：等两格",3000,()=>paint(2));
   Run("先等桌面合成，再画、马上交",4000,()=>{DwmFlush();paint(0);});
   Run("等桌面合成两次，再画、马上交",3000,()=>{DwmFlush();DwmFlush();paint(0);});
   double cpu=0;Run("光是交代给显卡（不含等）",1500,()=>{DwmFlush();double z=sw.Elapsed.TotalMilliseconds;paint(0);cpu=Math.Max(cpu,sw.Elapsed.TotalMilliseconds-z);});Say("  交代一格最慢 "+cpu.ToString("0.0")+" 毫秒");
  }pane.Dispose();}catch(Exception x){Say(x.ToString());}File.WriteAllText(Path.Combine(a[0],"bench.txt"),log.ToString(),new UTF8Encoding(false));return 0;}}
