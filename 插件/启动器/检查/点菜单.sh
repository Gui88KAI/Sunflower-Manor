#!/bin/bash
# 在看不见的桌面上右键她、点菜单第一项，看落在谁身上：bash 插件/启动器/检查/点菜单.sh
C="$PWD/dev/_chk"; mkdir -p "$C"; rm -f "$C/hit.txt" "$C/hit.exe"; W=$(cygpath -w "$PWD/插件/启动器"); A=(/nologo /optimize /nowarn:0649 /codepage:65001 /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /main:T "/out:$(cygpath -w "$C/hit.exe")")
for f in 插件/启动器/画/*; do b=$(basename "$f"); A+=("/resource:$(cygpath -w "$PWD/$f"),${b%.*}"); done; for f in 插件/启动器/检查/hit.cs 插件/启动器/*.cs; do A+=("$(cygpath -w "$PWD/$f")"); done
MSYS_NO_PATHCONV=1 /c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe "${A[@]}" 2>&1 | grep -a " error " | head -5
MSYS_NO_PATHCONV=1 dev/gemini/bin/Desk.exe run "$(cygpath -w "$C/hit.exe")" "$(cygpath -w "$C")" > /dev/null; for i in $(seq 1 45); do [ -f "$C/hit.txt" ] && break; sleep 1; done; cat "$C/hit.txt" 2>/dev/null || echo 没跑完
