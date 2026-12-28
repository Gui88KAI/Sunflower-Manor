# 把 dev/背景/成/ 里的图和 places.json 塞进 claude-startup/splash.js。图还没齐时，缺的时段先借别的顶着：python 装图.py [night=night dawn=night …]
import io,re,base64,json,sys,os
P='claude-startup/splash.js'; D='dev/背景/成/'; t=io.open(P,encoding='utf-8',newline='').read()
uri=lambda n:"'data:image/webp;base64,"+base64.b64encode(open(D+n,'rb').read()).decode()+"'"
use=dict(a.split('=') for a in sys.argv[1:]); T=('dawn','day','dusk','night'); L=json.load(open(D+'places.json',encoding='utf-8'))
NOTE="""  /* 四个时段的背景，都在她家的城堡庄园里：清晨 礼拜堂的回廊，白天 花园，傍晚 露台，夜里 藏书馆。
     每处四张：[天和远处（宽 4000 高 2025，下沿是地平线）, 哪里是云（红）哪里是远处的房子（绿）, 右边那道大尖拱, 左边近处的摆设]。提示词在 dev/背景/词/庄园/ */
"""
a=t.index("  /* 四个时段的天：") if "  /* 四个时段的天：" in t else t.index("  /* 四个时段的背景，都在她家"); b=t.index("\n  }\n",t.index("  var SKIES = {",a))+5
s=NOTE+"  var SKIES = {\n"+",\n".join("    %s: [%s]"%(k,",\n      ".join(uri('%s_%s.webp'%(use.get(k,k),n)) for n in ('far','veil','wall','near'))) for k in T)+"\n  }\n"
t=t[:a]+s+t[b:]
if "  var CREST_ART = [" in t: a=t.index("  /* 地上的家徽罗盘星"); b=t.index("\n  ]\n",a)+5; t=t[:a]+t[b:]
i=t.index("  /* 四个时段的背景，都在她家"); t=t[:i]+"  /* 地上的家徽罗盘星（太阳花嵌在八角罗盘里），月亮 */\n  var CREST_ART = [\n    "+uri('crest.webp')+",\n    "+uri('moon.webp')+"\n  ]\n"+t[i:]
pl="  /* 每个时段在庄园的哪儿。wall 是大尖拱、near 是近处的摆设，两张图摆在场景里的 [x, y, 宽, 高]；room 是不是在屋里；\n     lamps 灯火：[0 在拱那张图上 / 1 在摆设那张上, 横着几分之几, 竖着几分之几, 光多大, 多亮] */\n  var PLACES = {\n"+",\n".join("    %s: %s"%(k,json.dumps(L[use.get(k,k)],ensure_ascii=False).replace('"wall"','wall').replace('"near"','near').replace('"room"','room').replace('"lamps"','lamps')) for k in T)+"\n  }\n"
if "  var PLACES = {" in t: a=t.index("  /* 每个时段在庄园的哪儿。wall"); b=t.index("\n  }\n",a)+5; t=t[:a]+pl+t[b:]
else: i=t.index("  /* 系统里装的 Noto Serif SC 是可变字体"); t=t[:i]+pl+"\n"+t[i:]
io.open(P,'w',encoding='utf-8',newline='').write(t); print('装好',round(len(t)/1048576,1),'MB')
