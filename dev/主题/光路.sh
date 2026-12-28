#!/bin/bash
# 顺着头发走过去的那道光，路线图重做：先开着 node dev/server.js，再 bash dev/主题/光路.sh → 插件/启动器/旧/画/hair.png
cd "$(dirname "$0")/../.."; mkdir -p 插件/启动器/画
timeout 60 node dev/drive.js "http://127.0.0.1:5199/dev/%E4%B8%BB%E9%A2%98/%E5%85%89%E8%B7%AF.html" 600x400 "return await go()" && [ -f dev/_hair.png ] && mv dev/_hair.png 插件/启动器/旧/画/hair.png
