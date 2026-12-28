#!/bin/bash
# 在描图页面里跑一段：bash dev/主题/run.sh 脚本.js
timeout ${T:-100} node dev/drive.js "http://127.0.0.1:5199/dev/%E4%B8%BB%E9%A2%98/trace.html" 900x700 "const A=Object.getPrototypeOf(async function(){}).constructor;return await new A(await (await fetch('/dev/%E4%B8%BB%E9%A2%98/$1?'+Date.now())).text())()" 2>&1 | head -${N:-2} | cut -c1-${L:-900}
