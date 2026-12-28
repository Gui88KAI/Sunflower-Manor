#!/bin/bash
# 眼睛分层图 → 插件/启动器/旧/画/eye.png。先开着 node dev/server.js。脸或眼睛改过（跑完 场景.js）就重做：bash dev/主题/眼层.sh
# 睁、半睁、闭三格从 scene.ts 里画出来，开口涂绿，交给主机显卡（RIFE）补成六十格，挑十一格，抠掉绿，和原画对好颜色，没动的地方用原画。只重抠不重补：bash dev/主题/眼层.sh 抠
cd "$(dirname "$0")/../.."; P="http://127.0.0.1:5199/dev/%E4%B8%BB%E9%A2%98/%E7%9C%BC%E5%B1%82.html"; go(){ timeout ${2:-60} node dev/drive.js "$P?$1" 900x700 "while(!window.go)await new Promise(r=>setTimeout(r,50));return await window.go"; }
node -e "const fs=require('fs');fs.writeFileSync('dev/主题/scene.mjs',require('module').stripTypeScriptTypes(fs.readFileSync(process.env.USERPROFILE+'/.claude/my-plugins/sunflower-startup/hooks/scene.ts','utf8')))" 2>/dev/null
if [ "$1" != 抠 ]; then
  go step=send || exit 1; O="$RIFE_OUT/eye.mp4"; rm -f "$O"
  timeout 170 powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$RIFE_PS1" -InputFile "$(cygpath -w "$PWD/dev/eye_in.avi")" -Multiplier 20 -Crf 2 -Model rife-v4.6 -OutputName eye.mp4 2>&1 | tr -d '\r' | grep -E "Elapsed|rror|hrow"; cp "$O" dev/主题/眼层.mp4 || exit 1
fi
go "step=bake&v=/dev/%E4%B8%BB%E9%A2%98/%E7%9C%BC%E5%B1%82.mp4" 170; mkdir -p 插件/启动器/旧/画; mv dev/eye.png 插件/启动器/旧/画/eye.png; rm -f dev/eye_in.avi dev/eye_keys.jpg; ls -la 插件/启动器/旧/画/eye.png      # 看：dev/eye_view.jpg、dev/eye_look.jpg
