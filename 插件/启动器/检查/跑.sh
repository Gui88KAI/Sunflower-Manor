#!/bin/bash
# 在看不见的桌面上把启动器整个跑一遍，不会弹到屏幕上：bash 插件/启动器/检查/跑.sh [auto|pick] [最多几秒]
# auto 海报上晾 9 秒、按回车和 Esc，都不许走；点艺术字才走近她；半边脸上再晾 13 秒、按键，也不许走；点「进入 Claude」才走
# pick 在半边脸那页点一个模型再进去；no 点套餐里没有的那个（要点两下）；zone 在海报上把时区改成 UTC−5，看启动器记没记下来
# PLAY=文件夹 用那里的 play.html、film.js，EXE=程序 用那个启动器，都不给就用装着的
export MSYS_NO_PATHCONV=1; M=${1:-auto}; W=$(cygpath -w "$PWD/插件/启动器"); B="$HOME/.claude/my-plugins/sunflower-startup"; H="$PWD/dev/_hid"; mkdir -p "$H/$M"; HW=$(cygpath -w "$H"); C(){ powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$W\\编译.ps1" "$@" | tr -d '\r' | grep -v "^exit 0"; }
[ -f "$H/Watch.exe" ] || C -src "$W\\检查\\Watch.cs" -out "$HW\\Watch.exe"; [ -f "$H/Fake.exe" ] || C -src "$W\\检查\\Fake.cs" -out "$HW\\Fake.exe"; cp "$H/Fake.exe" "$H/$M/Fake$M.exe"; cp "${EXE:-$B/sunflower.exe}" "$H/$M/sf$M.exe"; cp "${PLAY:-$B}/play.html" "${PLAY:-$B}/film.js" "$H/$M/"
python - "$HW\\$M\\play.html" $M <<'P'
import io,sys
h=io.open(sys.argv[1],encoding='utf-8',newline='').read(); i=h.rindex('</body>')
io.open(sys.argv[1],'w',encoding='utf-8',newline='').write(h[:i]+"""<script>(async()=>{const nap=ms=>new Promise(r=>setTimeout(r,ms)),key=k=>dispatchEvent(new KeyboardEvent('keydown',{key:k,bubbles:true,cancelable:true})),say=t=>document.title='开屏动画 · '+t+' · 播放中',$=q=>document.querySelector(q);const tap=e=>{e.dispatchEvent(new PointerEvent('pointerdown',{bubbles:true}));e.click()},poster=()=>$('#again').classList.contains('on'),landed=async()=>{while(!poster())await nap(100);await nap(600)},near=async()=>{tap($('#enter'));while(!ClaudeHome.current())await nap(100);await nap(MODE==='auto'?1500:6500)},go=()=>tap($('#claude-home .ch-go'));
await nap(2500);key('Escape');await landed();
if(MODE==='auto'){await nap(9000);const a=poster();key('Enter');key('Escape');key(' ');await nap(1500);const b=poster()&&!ClaudeHome.current();say('海报上'+(a?'晾着不走':'自己走了')+'、'+(b?'按键不走':'按键走了')+($('#replay')?'、还有往前走':''));await nap(700);await near();await nap(13000);key('Enter');key('Escape');await nap(1500);say(ClaudeHome.current()&&!$('#curtain').classList.contains('on')?'半边脸晾着、按键都不走':'半边脸自己走了');await nap(700);go();return}
if(MODE==='zone'){const z=$('#zone');z.value='-5';z.dispatchEvent(new Event('change',{bubbles:true}));await nap(1500);await landed();await nap(900);await near();go();return}
await near();tap($('#claude-home .ch-chip'));await nap(2500);const S=document.querySelectorAll('#claude-home .ch-set button');if(MODE==='no'){const f=S[3];tap(f);await nap(900);say('只点了一下 '+(f.classList.contains('no')?'标了':'没标'));await nap(1500);tap(f)}else tap(S[0]);await nap(2200);go()})()</script>""".replace('MODE',repr(sys.argv[2]))+h[i:])
P
Z=$(cygpath -u "$TEMP")/sunflower-clock-test.json; rm -f "$Z"
timeout $((${2:-70}+15)) "$H/Watch.exe" "$HW\\$M\\sf$M.exe" "$HW\\$M\\Fake$M.exe" "$HW\\$M" ${2:-70} "sf-$M"; sed "s/^/[$M] /" "$H/$M/log.txt" | grep -v "small\|loading"
powershell.exe -NoProfile -Command "Get-Process Fake$M,sf$M -ErrorAction SilentlyContinue | Stop-Process -Force"
[ $M = zone ] && echo "[zone] 记下的时区：$(cat "$Z" 2>/dev/null || echo 没有)"
true
