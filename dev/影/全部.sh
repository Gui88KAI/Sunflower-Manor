#!/bin/bash
# 从原片到成品，十段全部重做一遍（先 node dev/server.js）：bash dev/影/全部.sh [只做哪几段…]。约十五分钟
L="${*:-wave idle read bow turn shy hop sit rise seat}"; LOW='base:[-68.4,254.78,.39378]'; HIGH='base:[-68.4,139.58,.39378]'; LOWP='base:[-4.4,254.78,.39378]'; HIGHP='base:[-4.4,139.58,.39378]'      # 带 P 的是左右加宽过 64 的（裙.js）
# 收尾：最后一格由显卡平滑走回头一格，接站姿严丝合缝。尾 成品名 原片 末尾秒 [中间补几格，默认 8]；前面剪的部分放 $CUT 里（不给就是从头到末尾）
尾(){ local t=$1 f=$2 e=$3 k=${4:-8} e2 p=""; e2=$(python -c "print(round($e+1/24,3))"); for i in $(seq 1 $((k-1))); do p="$p$i,"; done
 test -n "$CUT" || CUT="{from:'$f',cut:[0,$e2]}"
 bash dev/影/桥.sh "桥_$t尾" "{from:'$f',cuts:[[$e,$e2],[0,0.042]]}" $k
 bash dev/影/做.sh "{to:'$t',$EXTRA parts:[$CUT,{from:'桥_$t尾',dir:'剪',pick:[$p]},{from:'$f',cut:[0,0.042]}]}" $t; }
# 挥手、站着、看书、害羞：脚本来就不动，还是原来那几段，只把右靴换成新画的（靴.js）。坐下：靴子钉在地上（坐.js），整个人落到裙边碰地，一共 106 像素＝场景里 175.6
one(){ local CUT="" EXTRA=""; case $1 in
 wave) bash dev/影/桥.sh 桥_挥手 '{from:"挥手1",cuts:[[3,3.04],[3.917,3.958]]}' 4
       EXTRA="boots:[-68.363,254.85,.39379]," CUT="{from:'挥手1',cut:[0,3.04]},{from:'桥_挥手',dir:'剪',pick:[1,2,3]},{from:'挥手1',cut:[3.917,9.125]}"; 尾 挥手 挥手1 9.083; bash dev/影/烘.sh wave "{src:'挥手',$LOW,rate:2.7e6}";;
 idle) bash dev/影/桥.sh 桥_站着 '{from:"站着",cuts:[[3.375,3.417],[8.042,8.084]]}' 4
       EXTRA="boots:[-68.452,139.539,.39385]," CUT="{from:'站着',cut:[0,3.4]},{from:'桥_站着',dir:'剪',pick:[1,2,3]},{from:'站着',cut:[8.042,9.375]}"; 尾 站着成 站着 9.333; bash dev/影/烘.sh idle "{src:'站着成',$HIGH,rate:2.7e6}";;
 read) EXTRA="boots:[-68.451,254.784,.39385],"; 尾 看书成 看书 9.917; bash dev/影/烘.sh read "{src:'看书成',$LOW,rate:2.8e6}";;
 shy)  EXTRA="boots:[-68.416,139.542,.39382],"; 尾 害羞成 害羞 8.375; bash dev/影/烘.sh shy "{src:'害羞成',$HIGH,rate:2.6e6}";;
 bow)  尾 行礼 行礼3 9.792; bash dev/影/烘.sh bow "{src:'行礼',$HIGH,rate:3e6}";;
 turn) EXTRA="pad:[{side:0,a:169,b:180,only:'b',seam:1,boxb:[4,800,180,1005],y0:700,y1:1080}],"; 尾 转身 转身4 9.125; bash dev/影/烘.sh turn "{src:'转身',$HIGHP,rate:3.2e6}";;
 hop)  EXTRA="pad:[{side:0,a:54,b:72,mid:63,box:[4,715,140,890],boxb:[4,800,140,985],y0:640,y1:1040}],"; 尾 跳成 跳2 8.125; bash dev/影/烘.sh hop "{src:'跳成',$HIGHP,rate:2.8e6,air:1}";;
 sit)  bash dev/影/桥.sh 桥_坐下尾 "{parts:[{from:'坐下4',cut:[6.875,6.917]},{from:'坐着',cut:[0,0.042]}]}" 8
       bash dev/影/做.sh "{to:'坐下',sit:{base:[-68.4,254.78,.39378],from:47,start:49,end:98,sink:106},pad:[{side:0,a:74,b:91,mid:83.5,wide:.4,join:1,seam:1,box:[4,930,170,1150],boxb:[4,915,170,1175],y0:850,y1:1230},{side:1,a:74,b:100,only:'b',seam:1,boxb:[3,970,170,1160],y0:880,y1:1230}],parts:[{from:'坐下4',cut:[0,6.917]},{from:'桥_坐下尾',dir:'剪',pick:[1,2,3,4,5,6,7]},{from:'坐着',cut:[0,0.042]}]}" 坐下; bash dev/影/烘.sh sit "{src:'坐下',$LOWP,rate:3e6}";;
 rise) bash dev/影/做.sh '{to:"起来",parts:[{from:"坐下",dir:"剪",cut:[7.2,0]}]}' 起来; MAP=sit bash dev/影/烘.sh rise "{src:'起来',$LOWP,rate:3e6,gop:60}";;      # 坐下倒着放，要先有 sit
 seat) bash dev/影/做.sh '{to:"坐着成",pad:[{side:1,a:31,b:43,mid:37,join:1,seam:1,box:[3,790,170,990],y0:700,y1:1080},{side:1,a:66,b:84,mid:75,join:1,seam:1,box:[3,790,170,990],y0:700,y1:1080}],parts:[{from:"坐着",cut:[0,9.667]}]}' 坐着成; MAP=sit bash dev/影/烘.sh seat "{src:'坐着成',$LOWP,rate:2.4e6,dy:175.6}";;
 esac; }
for n in $L; do one $n > dev/影/成/记/$n.txt 2>&1; grep -qE "busy|No such file|rror:" dev/影/成/记/$n.txt && echo "$n 有问题，看 dev/影/成/记/$n.txt" || echo "$n 好了 $(date +%H:%M:%S)"; done
