# 把几个 js 塞进 index.html，双击就能打开。改完任何一个 js 都要跑一次
H='claude-startup/index.html'; h=open(H,encoding='utf-8',newline='').read()
for mark,f in [('即可播放 -->\n<script>','splash.js'),('<!-- 选模型的图案 models.js -->\n<script>','models.js'),('<!-- 半边脸和艺术字 face.js -->\n<script>','face.js'),('<!-- 主页面 home.js -->\n<script>','home.js'),('film.js，放在最后面，不耽误开场 -->\n<script>','film.js')]:
    s=open('claude-startup/'+f,encoding='utf-8',newline='').read().rstrip('\n'); a=h.index(mark)+len(mark); b=h.index('\n</script>',a)
    h=h[:a]+s.replace('</script','<\\/script')+h[b:]
    b=h.index('\n</script>',a); assert h[a:b].replace('<\\/script','</script')==s,f
open(H,'w',encoding='utf-8',newline='').write(h); print('synced')
