#!/bin/bash
# 在 cut.html 里跑一段脚本：bash dev/桌宠/run.sh "脚本" [秒]；脚本太长、引号多，写进文件传 @文件名
if [ "${1:0:1}" = "@" ]; then f="${1:1}"; keep=1; else f=$(mktemp ./dev/_run_XXXX.js); printf '%s' "$1" > "$f"; keep=; fi
timeout ${2:-50} node dev/drive.js "http://127.0.0.1:5199/dev/%E6%A1%8C%E5%AE%A0/cut.html" 900x700 "@$f"; r=$?; [ -z "$keep" ] && rm -f "$f"; exit $r
