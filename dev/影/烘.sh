#!/bin/bash
# 把补好帧的片子抠像、压成小片：bash dev/影/烘.sh wave '{src:"挥手",base:[-68.4,254.78,.39378],rate:5e6}'  → dev/影/成/wave.bin、wave.json
N=$1; [ -n "$MAP" ] && X=",map:$(python -X utf8 -c "import json;print(json.dumps(json.load(open('dev/影/成/$MAP.json',encoding='utf-8'))['map']))")"      # MAP=sit：位置和颜色照 sit 那段的来（头一格不是站着的，没法自己对）
{ cat dev/影/库.js dev/影/烘.js dev/影/对.js; echo "const C=Object.assign({codec:'av01.0.08M.08',rate:3e6},$2,{name:'$N'${X}});"; cat dev/影/压.js; } > "dev/_bake_$N.js"
timeout 280 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/sheet.html" 700x500 @"dev/_bake_$N.js" | head -2 | cut -c1-420
rm -f "dev/_bake_$N.js"; mv "dev/_clip_$N.bin" "dev/影/成/$N.bin"; mv "dev/_clip_$N.json" "dev/影/成/$N.json"; [ -f "dev/_clip_$N.jpg" ] && mv "dev/_clip_$N.jpg" "dev/影/成/$N.jpg"; ls -la "dev/影/成/$N.bin"
