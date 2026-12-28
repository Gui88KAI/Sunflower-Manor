#!/bin/bash
# 两格之间架一座桥：让主机显卡从 甲 走到 乙，中间补 倍数-1 格。bash dev/影/桥.sh 桥名 '{from:"站着",cuts:[[3.375,3.417],[8.042,8.084]]}' 倍数  → dev/影/剪/桥名.mp4，第 k 格是走了 k/倍数
N=$1; { cat dev/影/库.js; echo "const Q=Object.assign($2,{to:'$N'});"; cat dev/影/靴.js dev/影/坐.js dev/影/裙.js dev/影/剪.js; } > "dev/_cut_$N.js"
timeout 60 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/sheet.html" 700x500 @"dev/_cut_$N.js" | head -1; rm -f "dev/_cut_$N.js"
mv "dev/_cut_$N.mp4" "dev/_two_$N.mp4" || exit 1; bash dev/影/主机.sh "dev/_two_$N.mp4" "dev/影/剪/$N.mp4" -Multiplier $3 -Crf 4; rm -f "dev/_two_$N.mp4"
