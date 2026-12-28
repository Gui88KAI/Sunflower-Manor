#!/bin/bash
# 用文件方式打开（点桌面图标就是这样开的），看片子放不放得出来：bash dev/影/文件.sh 文件夹
EDGE="--ignore-gpu-blocklist" timeout 60 node dev/drive.js "file:///$(cygpath -m "$1")/play.html" 1280x720 "const nap=ms=>new Promise(r=>setTimeout(r,ms));await nap(1500);dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',bubbles:true}));while(!document.getElementById('again').classList.contains('on'))await nap(100);await nap(3800);const c=ClaudeStartup.current(),a=await c.advance(0);return [isSecureContext,ClaudeStartup.films().length,a.film,+a.at.toFixed(2),a.k,a.pose,a.still]"
