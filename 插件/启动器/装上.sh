#!/bin/bash
# 重新编译启动器，装进插件文件夹。侧栏那一条正开着的话先停掉（只停这个 exe 自己的）：bash 插件/启动器/装上.sh [输出位置]
W=$(cygpath -w "$PWD/插件/启动器"); O=$(cygpath -w "${1:-$HOME/.claude/my-plugins/sunflower-startup/sunflower.exe}")
powershell.exe -NoProfile -Command "Get-Process sunflower -ErrorAction SilentlyContinue | Where-Object { \$_.Path -eq '$O' } | Stop-Process -Force" >/dev/null 2>&1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$W\\编译.ps1" -src "$W" -out "$O" -icon "$W\\太阳花.ico" -art "$W\\画" | tr -d '\r'
