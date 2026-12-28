#!/bin/bash
# 半边脸的画或图案改了以后，重新做主题背景：先开着 node dev/server.js，再 bash dev/主题/重做.sh。改的是原画本身的话，还要跑 bash dev/主题/原画.sh（窗口里看到的是它）
cd "$(dirname "$0")/../.."; bash dev/主题/run.sh 描图.js && mv dev/_face.json dev/主题/face.json && rm -f dev/_t1.jpg && node dev/主题/图案.js && node dev/主题/场景.js && bash dev/主题/侧栏.sh
