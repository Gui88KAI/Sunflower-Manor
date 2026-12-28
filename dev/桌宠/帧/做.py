# 关键动作画齐（或画了一部分）以后，一条命令做成桌宠用的素材：对齐 → 主机补帧 → 打包。要先开着 node dev/server.js。
# 在会话文件夹里：python -X utf8 dev/桌宠/帧/做.py          全做
#                python -X utf8 dev/桌宠/帧/做.py pack     只重新打包（对齐和补帧用上次的）
import subprocess,sys,os,io,json,shutil,urllib.parse
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','..'))
F='dev/桌宠/帧'; M=6; URL='http://127.0.0.1:5199/dev/%E6%A1%8C%E5%AE%A0/cut.html'
# 父 → 子、补出来的哪几格要（共 5 格）；和 Reel.cs 里的 Edge 一致。没列出来的段（转身、走路、落地、起跳）不补帧，直接换图
ALL=[1,2,3,4,5]; ENDS=[1,2,5]      # 脸和小动作全要；手、书动得大的只要两头，中间两格是糊的
EDGES=[('base','shut',ALL),('base','happy',ALL),('base','sleep',ALL),('base','sway',ALL),('base','lookL',ALL),('base','lookR',ALL),('base','turn34',ALL),('base','turnR',ALL),
 ('base','wave0',ENDS),('wave0','wave1',ENDS),('wave1','wave2',ALL),('wave2','wave3',ALL),('base','bookS',ENDS),('bookS','bookM',ENDS),('bookM','book0',ENDS),('book0','book1',ENDS),('book1','book2',ALL),
 ('base','held',ENDS),('base','stretch0',ENDS),('stretch0','stretch',ENDS)]
def run(js,sec=280):
    io.open('dev/_run_py.js','w',encoding='utf-8',newline='\n').write(js)
    r=subprocess.run(['node','dev/drive.js',URL,'900x700','@dev/_run_py.js'],capture_output=True,text=True,encoding='utf-8',errors='replace',timeout=sec); os.remove('dev/_run_py.js'); print(r.stdout[-700:])
    if r.returncode or 'errors:' in r.stdout or 'FAIL' in r.stdout or 'Error' in r.stdout: print(r.returncode,r.stderr[-800:]); sys.exit('脚本出错')
def src(n): return io.open(F+'/'+n,encoding='utf-8').read()
def web(p): return '/'+urllib.parse.quote(p)
have=sorted(f[:-4] for f in os.listdir(F+'/原') if f.endswith('.png'))
only_pack='pack' in sys.argv[1:]; no_align='noalign' in sys.argv[1:] or only_pack; UHD=['-Uhd'] if 'uhd' in sys.argv[1:] else []
if not no_align:
    names=[(n,'flip' if n in('sideR','walkAR','walkBR','walkAR1') else 'side' if n.startswith('walk') else 'front','eyes' if n in('shut','lookL','lookR') else 'part' if n[:4] in('wave','book') else 'full') for n in have
           if 'all' in sys.argv[1:] or not os.path.exists(F+'/al_%s.png'%n) or os.path.getmtime(F+'/al_%s.png'%n)<os.path.getmtime(F+'/原/%s.png'%n)]      # 对齐过的不重做，all 是全部重做
    print('要对齐',len(names),'张')
    run('const NAMES='+json.dumps(names)+';'+src('lib.js')+src('对齐.js'))
    for n in have:
        if os.path.exists('dev/al_%s.png'%n): os.replace('dev/al_%s.png'%n,F+'/al_%s.png'%n)
    for b in('front','side'):
        if os.path.exists('dev/al_base_%s.png'%b): os.replace('dev/al_base_%s.png'%b,F+'/al_base_%s.png'%b)
shutil.copyfile(F+'/al_base_front.png',F+'/al_base.png'); shutil.copyfile(F+'/al_base_side.png',F+'/al_side.png')
keys=['base','side']+[n for n in have if os.path.exists(F+'/al_%s.png'%n)]
pairs=[(p,c,k) for p,c,k in EDGES if p in keys and c in keys]
video=None
if pairs:
    if not only_pack:
        files=[F+'/al_%s.png'%k for p,c,_ in pairs for k in (p,c)]
        run("const LIST=%s,OUT='pf_all.avi';"%json.dumps([web(f) for f in files])+src('补帧.js'))
        out=os.path.join(os.environ['RIFE_OUT'],'pf_all.mp4')
        if os.path.exists(out): os.remove(out)
        r=subprocess.run(['powershell.exe','-NoProfile','-ExecutionPolicy','Bypass','-File',os.environ['RIFE_PS1'],'-InputFile',os.path.abspath('dev/pf_all.avi'),'-Multiplier',str(M),'-Crf','3','-Model','rife-v4.6','-OutputName','pf_all.mp4']+UHD,capture_output=True,timeout=900)
        print(r.stdout.decode('gbk','replace')[-500:])
        os.remove('dev/pf_all.avi'); shutil.copyfile(out,F+'/片_all.mp4')
    video="'"+web(F+'/片_all.mp4')+"'"
run('const KEYS='+json.dumps(keys)+',PAIRS='+json.dumps(pairs)+',STEPS=%d,VIDEO=%s;'%(M,video or 'null')+src('lib.js')+src('取帧.js')+src('打包.js'))
os.replace('dev/reel.bin','插件/启动器/画/reel.bin')
print('关键画',len(keys),'张，过渡',len(pairs),'段；reel.bin',os.path.getsize('插件/启动器/画/reel.bin')//1024,'KB')
