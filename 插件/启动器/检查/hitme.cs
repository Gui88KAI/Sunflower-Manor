// 真桌面上放一块看不见的窗口（什么都没画）：程序的头一扇窗放不放得到最前，鼠标不在她身上点得穿、在她身上接得住。python 插件/启动器/检查/编.py hitme
using System;using System.Drawing;using System.IO;using System.Runtime.InteropServices;using System.Text;using System.Threading;using System.Windows.Forms;
static class T{[DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
 [STAThread]static int Main(string[] a){var log=new StringBuilder();int bad=0;Win.SetProcessDPIAware();var q=new Perch("t");Action<string,bool,bool> say=(n,top,mine)=>{Application.DoEvents();Thread.Sleep(60);Application.DoEvents();bool hit=WindowFromPoint(new Point(980,580))==q.Handle,ok=hit==mine&&Win.Pinned(q.Handle)==top;if(!ok)bad++;log.AppendLine((ok?"过   ":"不对 ")+n+"：在最前 "+Win.Pinned(q.Handle)+"，点着它 "+hit);};
  q.Put(900,500,160,160);say("刚露出来",false,false);q.Lift(true);say("放到最前",true,false);q.Solid=true;say("鼠标在她身上",true,true);q.Solid=false;say("鼠标不在她身上",true,false);q.Lift(false);say("放回普通一层",false,false);q.Lift(true);say("再放到最前",true,false);q.Dispose();
  log.AppendLine(bad==0?"都过了":bad+" 处不对");File.WriteAllText(Path.Combine(a[0],"hitme.txt"),log.ToString(),new UTF8Encoding(false));return bad;}}
