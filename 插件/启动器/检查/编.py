# 不开窗口的检查，编好就跑，东西都放在 dev/_chk/。在会话文件夹里：
#   python 插件/启动器/检查/编.py face 截图.png [bare]   认一遍页面，让显卡在后台画一遍，叠在截图上存成 face_*.jpg；bare 看新版插件的会话
#   python 插件/启动器/检查/编.py page 截图.png…          只认页面：侧栏多宽、字从哪儿开始、盖着的有几格
#   python 插件/启动器/检查/编.py plain 截图.png          没有显卡时的老办法
#   python 插件/启动器/检查/编.py side [lost|none]       跟着窗口走的整套：垫在最底下的一扇假窗口，挪、改大小、弹菜单、换页面；lost 显卡中途掉线，none 没有显卡
#   python 插件/启动器/检查/编.py shot [x,y,宽,高,放大]    截真窗口：shot_自己.png（没贴光）、shot_屏幕.png（看到的），给了范围再放大一块
# 同一项想同时跑两份（比如 pets b: 和 pets d:），各给一个 CHK_DIR=名字，东西就分开放在 dev/_chk/名字/
# 截图要用 Claude 窗口自己画的样子（PrintWindow），别用屏幕上的，那上面已经贴了光
import subprocess,sys,os,glob
sys.stdout.reconfigure(encoding='utf-8'); root=os.getcwd(); q=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); n=sys.argv[1]; out=os.path.join(root,'dev','_chk',os.environ.get('CHK_DIR','')).rstrip('\\/'); os.makedirs(out,exist_ok=True); exe=os.path.join(out,n+'.exe'); txt=os.path.join(out,n+'.txt')
a=[r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/nologo','/optimize','/nowarn:0649','/codepage:65001','/target:winexe','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/main:T','/out:'+exe]
r=subprocess.run(a+['/resource:%s,%s'%(f,os.path.splitext(os.path.basename(f))[0]) for f in glob.glob(os.path.join(q,'画','*'))]+[os.path.join(q,'检查',n+'.cs')]+glob.glob(os.path.join(q,'*.cs')),capture_output=True)
if r.returncode: print(r.stdout.decode('gbk','replace')[:3000]); sys.exit(1)
if os.path.exists(txt): os.remove(txt)
subprocess.run([exe,out]+[os.path.abspath(x) if os.path.exists(x) else x for x in sys.argv[2:]],timeout=int(os.environ.get("CHK_TIMEOUT","55")),cwd=out); print(open(txt,encoding='utf-8').read() if os.path.exists(txt) else '看 '+out)
