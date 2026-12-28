# 一格一格看动作。bash dev/strip.sh 动作 起点ms 间隔ms 张数 列数   → dev/_s_动作.jpg
A=$1; case $A in wave) X=960;Y=300;; esac
rm -f dev/_s_$A.jpg; timeout 170 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/pup.html" ${SIZE:-1280x720} "const c=await ready('day');const all=[],log=[];const P=window.__part||null;c.act('$A');for(let k=0;k<$2;k+=40)await c.advance(40);for(let i=0;i<$4;i++){const s=await c.advance($3);log.push((s.film||s.pose)+' '+s.at.toFixed(2)+' k'+s.k.toFixed(2));all.push(snap(${6:-300},${7:-430},${8:-[.555,.02,.94,1.0]}))}await sheet('_s_$A.jpg',all,$5);return log"
