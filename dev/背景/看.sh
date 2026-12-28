#!/bin/bash
# 看海报：bash dev/背景/看.sh "时段,时段" [毫秒] [宽x高] [存成] ；一张一格
T=$(printf "'%s'," ${1//,/ }); W=${3:-2558x1298}; w=${W%x*}; h=${W#*x}; n=$(echo $1 | tr ',' '\n' | wc -l); c=$((n>1?2:1)); cw=$((n>1?1000:1800)); timeout 110 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/sheet.html" $W "return await scenes('${4:-_bg3.jpg}',[${T%,}],[${2:-22000}],{},$c,$cw,Math.round($cw*$h/$w))" | cut -c1-500
