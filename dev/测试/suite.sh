# 先开着 node dev/server.js，再在项目文件夹里：bash dev/测试/suite.sh 1|2|3|4
r(){ timeout 110 node dev/drive.js "http://127.0.0.1:5199/dev/%E6%B5%8B%E8%AF%95/test.html?$2" 800x450 "while(typeof go!=='function')await new Promise(r=>setTimeout(r,50));return await go('$1')" | sed 's/","/\n/g'; }
case $1 in 1) r pick "" & r until "" & r calm "" & wait;; 2) r lost "lost=300,5600" & r lost "lost=2600,14900" & r nogl "" & wait;; 4) r touch "" & r calmtouch "" & r nogltouch "" & wait;; 3) r skip "" & r skip "stay=1" & wait;; esac
