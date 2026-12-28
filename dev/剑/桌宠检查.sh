#!/bin/bash
# 桌宠原来那几套都再过一遍（不露面）：动作两套、出场、纸条
python -X utf8 插件/启动器/检查/编.py pets 0-41 6500 6 > dev/_c1.txt 2>&1 & sleep 3; python -X utf8 插件/启动器/检查/编.py portal > dev/_c3.txt 2>&1 & wait
