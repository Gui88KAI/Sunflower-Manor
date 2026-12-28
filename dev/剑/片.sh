#!/bin/bash
# 做 pull.bin：bash dev/剑/片.sh [看哪几格，逗号隔开] [看图一格多宽]。主机补过帧的（拔A.mp4、拔B.mp4，每秒 120 格）在就用，不在就用原片（每秒 24 格）
P="${1:-}"; J=dev/_pull.js
{ cat dev/影/库.js; sed -n '1,48p' dev/影/烘.js; echo "const PEEK=[$P],PEEKW=${2:-240};"
if [ -f dev/剑/拔A.mp4 ] && [ -f dev/剑/拔B.mp4 ]; then echo "const FROM=[['/dev/%E5%89%91/%E6%8B%94A.mp4',0,120],['/dev/%E5%89%91/%E6%8B%94B.mp4',3.0,120]];"; else echo "const FROM=[['/dev/%E5%BD%B1/%E5%8E%9F/%E6%8B%94%E5%89%911.mp4',0,24]];"; fi
cat <<'K'
/* 成片第几秒 → 原片第几秒：伸手、使劲、拔起来都放快，剑翻过去那一下只有一格，正好被金光盖着 */
const KEYS=[[0,.15],[.30,.95],[.42,1.15],[.85,2.05],[1.0,2.45],[1.083,2.90],[1.10,2.93],[1.1167,2.9583],[1.1333,3.0],[1.38,3.46],[1.4834,3.62]];
const src=t=>{for(let i=1;i<KEYS.length;i++)if(t<=KEYS[i][0]+1e-6){const [a,b]=KEYS[i-1],[c,d]=KEYS[i];return b+(d-b)*(t-a)/(c-a)}return KEYS[KEYS.length-1][1]};
const PLAN=[];for(let n=0;n<=Math.round(KEYS[KEYS.length-1][0]*60);n++){const t=src(n/60),f=FROM.length>1&&t>=2.999?FROM[1]:FROM[0];PLAN.push([f[0],Math.round((t-f[1])*f[2])])}
K
cat dev/剑/片.js; } > $J
timeout 170 node dev/drive.js "http://127.0.0.1:5199/dev/%E5%89%91/%E7%A9%BA.html" 800x600 @$J; rm -f $J; [ -f dev/_pull.bin ] && mv dev/_pull.bin 插件/启动器/画/pull.bin; ls -la 插件/启动器/画/pull.bin
