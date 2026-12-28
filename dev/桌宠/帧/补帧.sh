#!/bin/bash
# 主机显卡补帧：bash dev/桌宠/帧/补帧.sh 短名 倍数 图1.png 图2.png …   → dev/桌宠/帧/片_短名.mp4（第 k×倍数 帧就是第 k 张原画）
# 要先开着 node dev/server.js。图的路径相对会话文件夹
S=$1; M=$2; shift 2; L=$(for f in "$@"; do python -c "import urllib.parse,sys;print(\"'/\"+urllib.parse.quote(sys.argv[1])+\"'\")" "$f"; done | paste -sd,)
bash dev/桌宠/run.sh "const LIST=[$L],OUT='pf_$S.avi';$(cat dev/桌宠/帧/补帧.js)" 120 || exit 1
rm -f "$RIFE_OUT/pf_$S.mp4"
timeout 560 powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$RIFE_PS1" -InputFile "$(cygpath -w "$PWD/dev/pf_$S.avi")" -Multiplier $M -Crf ${CRF:-3} -Model ${MODEL:-rife-v4.6} -OutputName "pf_$S.mp4" ${UHD:+-Uhd} 2>&1 | tr -d '\r' | grep -E "complete|OutFrames|InFrames|Elapsed|rror|hrow"
cp "$RIFE_OUT/pf_$S.mp4" "dev/桌宠/帧/片_$S.mp4" && ls -la "dev/桌宠/帧/片_$S.mp4" | awk '{print $5,$9}'; rm -f dev/pf_$S.avi
