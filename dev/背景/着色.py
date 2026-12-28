# 改了 frag.glsl 以后重新塞进 claude-startup/splash.js
import io
P='claude-startup/splash.js'; t=io.open(P,encoding='utf-8',newline='').read(); a=t.index("  var FRAG = `#version 300 es"); b=t.index("}`\n",a)+3
t=t[:a]+"  var FRAG = `"+io.open('dev/背景/frag.glsl',encoding='utf-8').read().rstrip('\n')+"`\n"+t[b:]
io.open(P,'w',encoding='utf-8',newline='').write(t); print('ok')
