#!/bin/bash
# 原画 → 插件/启动器/画/ 里的 face.jpg、lids.jpg、light.png。脸的画改过就重做：先开着 node dev/server.js，再 bash dev/主题/原画.sh [face|light|补|lids] （不写就全做）
# 眼皮中间的几格由主机的 RTX 补，补好的录像留在 dev/主题/眼皮.mp4；只重新挑格子用 lids
cd "$(dirname "$0")/../.."; P="http://127.0.0.1:5199/dev/%E4%B8%BB%E9%A2%98/%E5%8E%9F%E7%94%BB.html"; V="/dev/%E4%B8%BB%E9%A2%98/%E7%9C%BC%E7%9A%AE.mp4"; TO=插件/启动器/画; mkdir -p "$TO"
go(){ timeout ${2:-60} node dev/drive.js "$P?$1" 900x700 "while(!window.go)await new Promise(r=>setTimeout(r,50));return await window.go"; }
want(){ [ -z "$A" ] || [ "$A" = "$1" ]; }; A=$1
want face && { go step=face && mv dev/face.jpg "$TO/"; }
want light && { go step=light && mv dev/light.png "$TO/"; }
want 补 && { go step=send || exit 1; O="$RIFE_OUT/lids.mp4"; rm -f "$O"
  timeout 170 powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$RIFE_PS1" -InputFile "$(cygpath -w "$PWD/dev/lids_in.avi")" -Multiplier 20 -Crf 2 -Model rife-v4.6 -OutputName lids.mp4 2>&1 | tr -d '\r' | grep -E "Elapsed|rror|hrow"; cp "$O" dev/主题/眼皮.mp4 || exit 1; rm -f dev/lids_in.avi; }
want lids && { go "step=lids&v=$V" 90 && mv dev/lids.jpg "$TO/"; }
ls -la "$TO"
