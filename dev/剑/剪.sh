#!/bin/bash
# 从 dev/影/原/ 里剪一段，送主机补成 5 倍（每秒 120 格）：bash dev/剑/剪.sh 从哪段 存成 起秒 止秒
N=$2; { cat dev/影/库.js; echo "const Q={from:'$1',to:'$N',cuts:[[$3,$4]]};"; cat dev/影/靴.js dev/影/坐.js dev/影/裙.js dev/影/剪.js; } > "dev/_cut_$N.js"
timeout 90 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/sheet.html" 700x500 @"dev/_cut_$N.js" | head -1; rm -f "dev/_cut_$N.js"
mv "dev/_cut_$N.mp4" "dev/_two_$N.mp4" || exit 1; bash dev/影/主机.sh "dev/_two_$N.mp4" "dev/剑/$N.mp4" -Multiplier 5 -Crf 4; rm -f "dev/_two_$N.mp4"
