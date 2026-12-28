# 把压好的片子写成 claude-startup/film.js，把放不了片子时用的几张画塞进 splash.js：python -X utf8 dev/影/装.py
import io,json,base64,os,sys
sys.stdout.reconfigure(encoding='utf-8')
D='dev/影/成/'; LIST=json.load(io.open('dev/影/片单.json',encoding='utf-8'))
out=['/* 她的动作片，splash.js 里 FILMS 那一节有说明。由 dev/影/装.py 写出来，不要手改 */\n;(function () {\n  var S = window.ClaudeStartup\n  if (!S || !S.film) return\n']; tot=0
for n,o in LIST.items():
    if not os.path.exists(D+n+'.json'): print('还没有',n); continue
    m=json.load(io.open(D+n+'.json',encoding='utf-8')); b=open(D+n+'.bin','rb').read(); assert sum(m['len'])==len(b),n
    meta={k:m[k] for k in ('at','w','h','fps','n','codec','keys','len','feet','step') if k in m}; meta['fps']=round(m['fps'],3)
    for k in ('rate','free','pose','cues'):
        if k in o: meta[k]=o[k]
    out.append("  S.film('%s', %s,\n    '%s')\n"%(n,json.dumps(meta,separators=(',',':')),base64.b64encode(b).decode())); tot+=len(b); print(n,m['n'],'格',round(m['n']/m['fps'],2),'秒',len(b)>>10,'KB')
out.append('  S.filmsReady()\n})()\n'); t=''.join(out); io.open('claude-startup/film.js','w',encoding='utf-8',newline='').write(t); print('film.js',round(len(t)/1048576,1),'MB')
