#!/bin/bash
# 真的页面（带钟点、按钮）停在海报上什么样：bash dev/背景/真页.sh 时区 存成.jpg [宽x高] ；用时区来挑时段
export EDGE="--ignore-gpu-blocklist"; cp "$HOME/.claude/my-plugins/sunflower-startup/play.html" dev/_play.html
timeout 70 node dev/drive.js "http://127.0.0.1:5199/dev/_play.html#tz=$1&plan=Pro&no=fable" ${3:-2558x1298} "await new Promise(r=>setTimeout(r,2500));dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',bubbles:true}));const again=document.getElementById('again');for(let i=0;i<200&&!again.classList.contains('on');i++)await new Promise(r=>setTimeout(r,100));await new Promise(r=>setTimeout(r,2600));return [document.getElementById('now').textContent,document.getElementById('zone').selectedOptions[0].textContent,ClaudeStartup.period(),document.title]~~shot:$2"
