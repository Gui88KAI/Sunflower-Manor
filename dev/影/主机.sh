#!/bin/bash
# 交给主机显卡补帧，忙就等着再试：bash dev/影/主机.sh 输入.mp4 输出.mp4 -TargetFps 60   或 -Multiplier 4。主机一次只接一个活
I=$1; O=$2; shift 2; K=c01_$(echo -n "$O" | md5sum | cut -c1-8); cp "$I" "dev/影/剪/$K.mp4"; R="$RIFE_OUT/$K.mp4"; rm -f "$R"
for i in $(seq 1 30); do
 T=$(timeout 170 powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$RIFE_PS1" -InputFile "$(cygpath -w "$PWD/dev/影/剪/$K.mp4")" "$@" -OutputName "$K.mp4" 2>&1 | tr -d '\r')
 echo "$T" | grep -q "busy with job" && { sleep 4; continue; }
 echo "$T" | grep -E "OutFrames|Elapsed|rror|hrow"; break
done
rm -f "dev/影/剪/$K.mp4"; rm -f "$O"; cp "$R" "$O" && ls -la "$O" | awk '{print $5,$9}'
