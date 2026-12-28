// 开屏动画在放的时候桌宠要等着。python 插件/启动器/检查/编.py wait
using System;using System.IO;using System.Text;using System.Threading;
static class T{static int Main(string[] a){var log=new StringBuilder();int bad=0;Action<string,bool> must=(w,ok)=>{if(!ok)bad++;log.AppendLine((ok?"过  ":"不对 ")+w);};
 must("没在放动画",!Pet.SplashOn());bool first;using(var m=new Mutex(true,"sunflower-startup-launcher",out first)){must("动画在放，认得出",first&&Pet.SplashOn());}must("放完了，放行",!Pet.SplashOn());
 File.WriteAllText(Path.Combine(a[0],"wait.txt"),log.ToString(),new UTF8Encoding(false));return bad;}}
