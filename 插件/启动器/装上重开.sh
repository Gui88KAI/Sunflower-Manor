#!/bin/bash
# 先在旁边编一份，编过了才装上、重新开起来（编不过就不动正在跑的）：bash 插件/启动器/装上重开.sh
W="$PWD/插件/启动器"; R=$(powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$W/编译.ps1")" -src "$(cygpath -w "$W")" -out "$(cygpath -w "$PWD/dev/_try.exe")" -icon "$(cygpath -w "$W/太阳花.ico")" -art "$(cygpath -w "$W/画")" | tr -d '\r' | grep -v warning); rm -f dev/_try.exe
echo "$R" | grep -q "exit 0" || { echo "$R" | tail -4; exit 1; }
bash 插件/启动器/装上.sh | grep -v warning | tail -1
powershell.exe -NoProfile -Command "Start-Process -FilePath \"\$env:USERPROFILE\\.claude\\my-plugins\\sunflower-startup\\sunflower.exe\" -ArgumentList '/side','full'"
