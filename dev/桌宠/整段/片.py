# 把生好的视频做成桌宠用的动作：python -X utf8 dev/桌宠/整段/片.py [哪几段视频]。每段视频单独做好放在 段/，最后合成 画/moves.bin、画/movelist.txt。要先开着 node dev/server.js
import io,json,os,re,struct,subprocess,sys
from concurrent.futures import ThreadPoolExecutor
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','..')); D='dev/桌宠/整段'; os.makedirs(D+'/段',exist_ok=True); sys.stdout.reconfigure(encoding='utf-8')
JOBS=json.load(io.open(D+'/片单.json',encoding='utf-8')); lib=io.open('dev/影/库.js',encoding='utf-8').read()+''.join(io.open('dev/影/烘.js',encoding='utf-8').readlines()[:48]); body=io.open(D+'/片.js',encoding='utf-8').read()
def one(job):
    n=job['from']; js='dev/_m_%s.js'%n; io.open(js,'w',encoding='utf-8',newline='\n').write(lib+'\nconst JOB='+json.dumps(job,ensure_ascii=False)+';\n'+body.replace("'_part.bin'","'_part_%s.bin'"%n))
    r=subprocess.run(['node','dev/drive.js','http://127.0.0.1:5199/dev/%E5%89%91/%E7%A9%BA.html','800x600','@'+js],capture_output=True,text=True,encoding='utf-8',errors='replace',timeout=170); os.remove(js); f='dev/_part_%s.bin'%n
    if not os.path.exists(f): return n+' 出错 '+r.stdout[-400:]
    info=json.loads(json.loads(r.stdout.split('\n')[0])); os.replace(f,D+'/段/%s.bin'%n); io.open(D+'/段/%s.json'%n,'w',encoding='utf-8').write(json.dumps(info,ensure_ascii=False)); return n+' %d 格 %d KB'%(info['count'],info['kb'])
want=sys.argv[1:]; todo=[j for j in JOBS if os.path.exists('dev/影/原/%s.mp4'%j['from']) and (j['from'] in want or not want)]
with ThreadPoolExecutor(2) as ex:
    for s in ex.map(one,todo): print(s)
parts=[(json.load(io.open(D+'/段/%s.json'%j['from'],encoding='utf-8')),open(D+'/段/%s.bin'%j['from'],'rb').read()) for j in JOBS if os.path.exists(D+'/段/%s.bin'%j['from'])]
if parts:
    i=parts[0][0]; open('插件/启动器/画/moves.bin','wb').write(b'C1RL'+struct.pack('<iiiii',24,i['feet'][0],i['feet'][1],i['fig'],sum(p[0]['count'] for p in parts))+b''.join(p[1] for p in parts))
    io.open('插件/启动器/画/movelist.txt','w',encoding='utf-8',newline='\n').write('\n'.join(r for p in parts for r in p[0]['rows'])+'\n'); print(io.open('插件/启动器/画/movelist.txt',encoding='utf-8').read(),os.path.getsize('插件/启动器/画/moves.bin')//1024,'KB')
