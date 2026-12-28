// 只认页面，不画。先考几张自己拼的页面，再认给的截图。python 插件/启动器/检查/编.py page [截图.png…]
using System;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Text;
static class T{
 static StringBuilder log=new StringBuilder();static int bad;static void Say(string s){log.AppendLine(s);}static void Must(string what,bool ok,string more){if(!ok)bad++;Say((ok?"过  ":"不对 ")+what+(ok?"":"："+more));}
 static Color C(int r,int g,int b){return Color.FromArgb(r,g,b);}
 /** 拼一张：侧栏宽、侧栏色、页面色、线、字从哪儿到哪儿 */
 static Bitmap Make(int w,int h,int edge,Color side,Color page,Color line,int from,int to,bool isBlank,Action<Graphics> more){
  var b=new Bitmap(w,h,PixelFormat.Format32bppRgb);using(var g=Graphics.FromImage(b))using(var f=new Font("Microsoft YaHei UI",11f))using(var t=new SolidBrush(C(246,234,219))){g.Clear(page);if(edge>0){using(var s=new SolidBrush(side))g.FillRectangle(s,0,0,edge,h);using(var s=new SolidBrush(line))g.FillRectangle(s,edge,0,1,h);for(int y=70;y<h-60;y+=37)g.DrawString("给向日葵写一首开场诗",f,t,18,y);using(var s=new SolidBrush(C(64,58,60)))g.FillRectangle(s,9,h-190,edge-20,34);}
   if(!isBlank)for(int y=80;y<h-160;y+=29)g.DrawString("说到一半才起名字，用新名字再报一遍。".Substring(0,8+y%9),f,t,from,y);using(var s=new SolidBrush(C(34,33,42)))using(var p=new Pen(C(60,58,66))){var r=new Rectangle(from-14,h-110,to-from+28,60);g.FillRectangle(s,r);g.DrawRectangle(p,r);}if(more!=null)more(g);}return b;}
 static void Card(Graphics g,int x,int y,int w,int h){using(var s=new SolidBrush(C(33,30,43)))g.FillRectangle(s,x,y,w,h);using(var f=new Font("Microsoft YaHei UI",10f))for(int i=12;i<h-20;i+=30)g.DrawString("重命名",f,Brushes.White,x+14,y+i);}
 static Page Read(Bitmap b,Trace tr,Page last){int h=b.Height,w=Math.Min((int)Math.Round(648*Place.S(h))-6,b.Width);byte[] px;using(var c=b.Clone(new Rectangle(0,0,w,h),PixelFormat.Format32bppRgb))px=Sheet.Bytes(c);return Page.Look(px,w,h,b.Width,tr,last);}
 static int At(Page p,int x,int y){return p.Open[y/Page.Cell*p.Across+x/Page.Cell];}
 static string S(Page p){return p.Kind+" 侧栏 "+p.Edge+" 字 "+p.Column+" 底 "+string.Join(",",p.Floor)+" 暗 "+p.Dim.ToString("0.00")+" 盖 "+p.Shut+" "+p.Why;}
 [STAThread]static int Main(string[] a){try{Run(a);}catch(Exception x){bad++;Say(x.ToString());}Say(bad==0?"都过了":bad+" 处不对");File.WriteAllText(Path.Combine(a[0],"page.txt"),log.ToString(),new UTF8Encoding(false));return bad;}
 /** 应用自己画的几条横线：右边标题栏在 48 行，侧栏顶上在 52 行、底下在 1201 行 */
 static void Lines(Graphics g){using(var s=new SolidBrush(C(20,19,30)))g.FillRectangle(s,267,0,2300,48);using(var s=new SolidBrush(C(48,46,54)))g.FillRectangle(s,267,48,2300,1);using(var s=new SolidBrush(C(42,42,48))){g.FillRectangle(s,0,52,266,1);g.FillRectangle(s,0,1201,266,1);}using(var f=new Font("Microsoft YaHei UI",11f)){g.SetClip(new Rectangle(0,1180,266,21));g.DrawString("一行标题，字正好被线切掉一半",f,Brushes.White,18,1188);g.ResetClip();}}
 static bool Has(Page p,int a,int b,int c){return p.HeadY==a&&p.TopY==b&&p.LowY==c;}
 static void Run(string[] a){
  var tr=new Trace(Face.Art("strip"));Color s1=C(14,15,24),p1=C(11,12,21),l1=C(37,37,44),s2=C(31,31,31),p2=C(25,25,25),l2=C(46,46,46);Page p,q,r0=null;
  using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,null)){p=Read(b,tr,null);Must("新版插件的会话",p.Kind==Page.Sort.Plain&&p.Edge==266&&Math.Abs(p.Column-902)<8&&p.Seam!=null&&p.Shut<6,S(p));}
  using(var b=Make(2558,1250,266,s2,p2,l2,1000,1840,true,null)){q=Read(b,tr,null);Must("新建对话的页面",q.Kind==Page.Sort.Plain&&q.Edge==266&&Math.Abs(q.Column-986)<8&&q.Shut<6,S(q));}
  using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,g=>{Card(g,300,60,230,300);Card(g,12,800,250,330);})){q=Read(b,tr,p);Must("弹了两个菜单：让开，字从哪儿开始不变",q.Kind==Page.Sort.Plain&&Math.Abs(q.Column-902)<8&&At(q,400,200)==0&&At(q,130,950)==0&&At(q,700,600)==255&&At(q,130,300)==255,S(q)+" "+At(q,400,200)+" "+At(q,130,950));}
  using(var b=Make(2558,1250,266,C(6,6,10),C(5,5,9),C(15,15,18),916,1920,false,g=>{using(var s=new SolidBrush(Color.FromArgb(150,0,0,0)))g.FillRectangle(s,300,60,100,1);Card(g,560,200,1400,800);})){q=Read(b,tr,p);Must("开了大窗口，后面压暗",q.Kind==Page.Sort.None||q.Dim<.6&&At(q,900,500)==0,S(q));}
  foreach(var k in new[]{.6,.33,.2,.1}){Page d;using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,g=>{Lines(g);using(var s=new SolidBrush(Color.FromArgb((int)(255*(1-k)),0,0,0)))g.FillRectangle(s,0,0,2558,1250);Card(g,700,200,1200,800);})){using(var n=Make(2558,1250,266,s1,p1,l1,916,1920,false,Lines))r0=Read(n,tr,null);d=Read(b,tr,r0);Must("压暗到 "+k+"：脸还在，跟着一起暗",d.Kind==Page.Sort.Plain&&Math.Abs(d.Dim-k)<.07&&d.Edge==266&&Math.Abs(d.Column-r0.Column)<8&&At(d,900,500)==0&&d.HeadY==48,S(d)+" "+d.HeadY);}
   using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,Lines)){q=Read(b,tr,d);Must("　再亮回来",q.Kind==Page.Sort.Plain&&q.Dim==1&&q.Edge==266&&q.Head[2]==20,S(q));}}
  using(var b=Make(2558,1250,0,s1,p1,l1,780,1790,false,null)){q=Read(b,tr,p);Must("侧栏收起来",q.Kind==Page.Sort.Plain&&q.Edge==0&&Math.Abs(q.Column-766)<8&&q.Dim==1,S(q));}
  using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,g=>g.FillRectangle(Brushes.White,930,300,600,320))){q=Read(b,tr,p);Must("对话里有白底的图：让开",q.Kind==Page.Sort.Plain&&At(q,1100,450)==0&&At(q,600,450)==255,S(q));}
  using(var b=Make(2558,1250,266,s1,s1,s1,916,1920,false,null)){q=Read(b,tr,p);Must("侧栏和右边同色、没有线：侧栏还在",q.Kind==Page.Sort.Plain&&q.Edge==266&&Math.Abs(q.Column-902)<8,S(q));}
  using(var b=Make(2558,1250,266,s1,p1,l1,500,1500,true,g=>{using(var f=new Font("Microsoft YaHei UI",11f))for(int y=200;y<520;y+=30)g.DrawString("说到一半才起名字，用新名字再报一遍。",f,Brushes.White,500,y);})){q=Read(b,tr,null);Func<int,int,int> w=(x,y)=>q.Words[y/Page.Cell*q.Across+x/Page.Cell];
   Must("认得出字在哪儿：字后面满，离远了没有",w(600,350)>240&&w(600,900)<12&&w(1100,350)<12&&w(330,350)<30,S(q)+" "+w(600,350)+" "+w(600,900)+" "+w(1100,350)+" "+w(330,350));
   int most=0;for(int y=0;y<q.Down;y++)for(int x=0;x<22;x++)most=Math.Max(most,q.Words[y*q.Across+x]);Must("侧栏不盖蒙版：一格都没有",most==0,most+"");}
  using(var b=Make(1200,800,266,s1,p1,l1,292,1176,false,g=>{using(var f=new Font("Microsoft YaHei UI",11f))for(int y=200;y<520;y+=30)g.DrawString("说到一半才起名字，用新名字再报一遍。",f,Brushes.White,292,y);})){q=Read(b,tr,null);int most=0;for(int y=0;y<q.Down;y++)for(int x=0;x<17;x++)most=Math.Max(most,q.Words[y*q.Across+x]);
   Must("窄窗口：正文照样压，侧栏里的字后面还是没有",q.Words[350/Page.Cell*q.Across+400/Page.Cell]>240&&most==0,q.Words[350/Page.Cell*q.Across+400/Page.Cell]+" "+most+" "+S(q));}
  Page r;using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,Lines)){r=Read(b,tr,null);Must("三条横线都找得到",Has(r,48,52,1201)&&r.Head[2]==20&&r.Rule[2]==48&&r.Top[2]==42,r.HeadY+","+r.TopY+","+r.LowY);}
  using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,g=>{Lines(g);Card(g,60,30,300,260);})){q=Read(b,tr,r);Must("菜单挡住了线，照上一眼的",Has(q,48,52,1201),q.HeadY+","+q.TopY+","+q.LowY+" "+S(q));}
  using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,false,null)){q=Read(b,tr,r);Must("没有线就不找",Has(q,-1,-1,-1),q.HeadY+","+q.TopY+","+q.LowY);}
  using(var b=Make(1200,800,266,s1,p1,l1,292,1176,false,null)){q=Read(b,tr,null);Must("窄窗口",q.Kind==Page.Sort.Plain&&q.Edge==266&&q.Column<300,S(q));}
  using(var b=Make(2558,1250,266,C(245,244,240),C(255,255,255),C(225,225,225),916,1920,false,null)){q=Read(b,tr,null);Must("浅色的页面不画",q.Kind==Page.Sort.None,S(q));}
  using(var b=Make(2558,1250,266,s1,p1,l1,916,1920,true,g=>{using(var s=new SolidBrush(p1))g.FillRectangle(s,300,1100,2258,150);})){q=Read(b,tr,null);Must("还在加载、什么字都没有",q.Kind==Page.Sort.Plain&&q.Column>800&&q.Column<960,S(q));}
  for(int i=1;i<a.Length;i++)using(var b=new Bitmap(a[i])){int m=b.Width>2560?8:0;using(var c=b.Clone(new Rectangle(m,m,b.Width-2*m,b.Height-2*m),PixelFormat.Format32bppRgb))Say(Path.GetFileName(a[i])+" "+S(Read(c,tr,null)));}
 }}
