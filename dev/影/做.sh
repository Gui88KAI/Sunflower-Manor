#!/bin/bash
# 剪 + 主机补到 60 格：bash dev/影/做.sh '{from:"挥手1",to:"挥手",cuts:[[0,3.04],[3.9,6.4]]}' 挥手   → dev/影/补/挥手.mp4
N=$2; { cat dev/影/库.js; echo "const Q=$1;"; cat dev/影/靴.js dev/影/坐.js dev/影/裙.js dev/影/剪.js; } > "dev/_cut_$N.js"
timeout 100 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/sheet.html" 700x500 @"dev/_cut_$N.js" | head -2; mv "dev/_cut_$N.mp4" "dev/影/剪/$N.mp4" || exit 1; rm -f "dev/_cut_$N.js"
bash dev/影/主机.sh "dev/影/剪/$N.mp4" "dev/影/补/$N.mp4" -TargetFps ${FPS:-60} -Crf 8
