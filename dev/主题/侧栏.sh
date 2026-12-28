#!/bin/bash
# 半边脸改了以后，重拍侧栏那一条，再编译进启动器：先开着 node dev/server.js，跑完 场景.js，再 bash dev/主题/侧栏.sh
node -e "const fs=require('fs');fs.writeFileSync('dev/主题/scene.mjs',require('module').stripTypeScriptTypes(fs.readFileSync(process.env.USERPROFILE+'/.claude/my-plugins/sunflower-startup/hooks/scene.ts','utf8')))" 2>/dev/null
timeout 60 node dev/drive.js "http://127.0.0.1:5199/dev/%E4%B8%BB%E9%A2%98/%E4%BE%A7%E6%A0%8F.html" 1464x1536 "return await window.go~~nap:200~~shot:_strip.jpg" && mv dev/_strip.jpg 插件/启动器/画/strip.jpg && bash 插件/启动器/装上.sh
