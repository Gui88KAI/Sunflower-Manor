#!/bin/bash
# 在无头浏览器里跑一段：bash dev/剑/跑.sh 哪个.js [前面加的一行]
{ cat dev/剑/lib.js; echo "$2"; cat "dev/剑/$1"; } > "dev/_j_$$.js"; timeout 100 node dev/drive.js "http://127.0.0.1:5199/dev/%E5%89%91/%E7%A9%BA.html" 800x600 @"dev/_j_$$.js"; rm -f "dev/_j_$$.js"
