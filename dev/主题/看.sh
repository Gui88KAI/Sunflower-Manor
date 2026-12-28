#!/bin/bash
# 看背景放进窗口里的样子：看.sh "[[x,y,宽,高,{姿势}或null或\"live\",模型],…]" 画布宽x高 [附加参数 a=暗纱透明度 raw=1 只看背景] → dev/_w.jpg
node -e "const fs=require('fs');fs.writeFileSync('dev/主题/scene.mjs',require('module').stripTypeScriptTypes(fs.readFileSync(process.env.USERPROFILE+'/.claude/my-plugins/sunflower-startup/hooks/scene.ts','utf8')))" 2>/dev/null
V=$(python -c "import urllib.parse,sys;print(urllib.parse.quote(sys.argv[1]))" "$1"); timeout 60 node dev/drive.js "http://127.0.0.1:5199/dev/%E4%B8%BB%E9%A2%98/%E7%AA%97%E5%8F%A3.html?v=$V&$3" $2 "return await window.go~~nap:${NAP:-300}~~shot:_w.jpg" 2>&1 | tail -2
