# 换模型的几种情形，拿真引擎各走一遍：不发话、不花额度，插件用改了名的副本，碰不到真正的设置。在会话文件夹里：bash 插件/检查换模型/跑.sh [A B …]
D="$(cd "$(dirname "$0")" && pwd)"; T=/tmp/swcheck; W="$(cygpath -m $T)"; mkdir -p $T/logs; P="$(cygpath -m "$HOME/.claude/my-plugins/sunflower-startup")"
python -X utf8 "$(cygpath -m "$D")/副本.py" "$W" "$P" || exit 1
CL=$(ls -d "$LOCALAPPDATA"/Claude-Data/*/claude-code/*/*/claude.exe | tail -1)
r(){ local n=$1; shift; timeout 45 node "$(cygpath -m "$D")/真引擎.js" "$CL" "$W" "$n" "$@" > $T/logs/$n.txt 2>&1; }
one(){ case $1 in
  A) r A sonnet idle 0 6;;                    # 开屏里选套餐内的：菜单和引擎一起变
  B) r B fable idle 0 6;;                     # 选套餐外的：服务器不收，说清楚，还是原来的
  C) r C haiku busy 0 6;;                     # 会话正在跑：应用先答应，等引擎点头
  D) r D fable busy 0 6;;                     # 正在跑、不收：菜单自己改回去，说清楚
  E) r E sonnet idle 5000 12;;                # 工具接得晚：等它接上再换
  F) r F fable busy 5000 11;;
  G) r G sonnet idle none 26;;                # 一直没有工具：二十秒后只换引擎
  H) r H fable idle none 26;;                 # 一直没有工具、又在套餐外：不硬换
  K) r K none idle 0 7 "model haiku";;       # 自己输 /model：菜单跟过去
  L) r L none idle 0 9 "model fable";;       # 自己输 /model 换到套餐外的：不去反复拨菜单
esac; }
S="${*:-A B C D E F G H K L}"; i=0; for n in $S; do one $n & i=$((i+1)); [ $((i%4)) = 0 ] && wait; done; wait; for n in $S; do cat $T/logs/$n.txt; done
