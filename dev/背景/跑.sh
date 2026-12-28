#!/bin/bash
# 在 plate.html 里带着 工具.js 跑一段：bash dev/背景/跑.sh "脚本" [秒]
f=$(mktemp ./dev/_run_XXXX.js); { cat dev/背景/工具.js; printf '%s' "$1"; } > "$f"; timeout ${2:-60} node dev/drive.js "http://127.0.0.1:5199/dev/%E8%83%8C%E6%99%AF/plate.html" 800x600 "@$f"; r=$?; rm -f "$f"; exit $r
