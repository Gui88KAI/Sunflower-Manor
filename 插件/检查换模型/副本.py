# 插件的副本：换个名字、记录写到临时目录，碰不到真正的设置
import sys,io,re,shutil,os
S,P=sys.argv[1:3]
shutil.rmtree(S+'/mod',ignore_errors=True); os.makedirs(S+'/mod')
for d in ('.claude-plugin','hooks'): shutil.copytree(P+'/'+d,S+'/mod/'+d)
p=S+'/mod/.claude-plugin/plugin.json'; t=io.open(p,encoding='utf-8').read(); t=t.replace('"name": "sunflower-startup"','"name": "sunflower-swtest"'); assert 'sunflower-swtest' in t; io.open(p,'w',encoding='utf-8').write(t)
p=S+'/mod/hooks/sword.ts'; t=io.open(p,encoding='utf-8').read(); assert t.count('${home}/.claude/')==2; t=t.replace('${home}/.claude/',S+'/logs/sword-'); io.open(p,'w',encoding='utf-8').write(t)      # 叫桌宠的那两个文件也换地方：别把真的桌宠叫过来
p=S+'/mod/hooks/register.tsx'; t=io.open(p,encoding='utf-8').read()
for n in sorted(set(re.findall(r'\$\{home\}/\.claude/(sunflower-[a-z]+\.json)',t))): t=t.replace('${home}/.claude/'+n,'${await $.env.get("SWTEST_DIR")}/'+n)
assert '${home}/.claude/sunflower-' not in t
# 收着时右边那句提醒，记下来看
a="    b.said = said\n"; assert t.count(a)==1; t=t.replace(a,a+"    void (async () => $.fs.write(`${await $.env.get('SWTEST_DIR')}/quota.txt`, said))()\n")
io.open(p,'w',encoding='utf-8').write(t)
