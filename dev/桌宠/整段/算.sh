#!/bin/bash
# 在无头浏览器里跑一段要逐格解码视频的：bash dev/桌宠/整段/算.sh 找圈.js "const VIEW={…};"（先开 node dev/server.js）
{ cat dev/影/库.js; head -48 dev/影/烘.js; echo "$2"; cat "dev/桌宠/整段/$1"; } > "dev/_c_$$.js"; timeout 160 node dev/drive.js "http://127.0.0.1:5199/dev/%E5%89%91/%E7%A9%BA.html" 800x600 @"dev/_c_$$.js"; rm -f "dev/_c_$$.js"
