# 把 claude-startup/index.html 改成启动器用的 play.html：海报 → 半边脸（选模型）→ 关窗口，露出真正的 Claude。
# 动画改完以后在项目文件夹里跑一次：python -X utf8 插件/打包.py [存到哪个 play.html]。不给就装进 ~/.claude/my-plugins/sunflower-startup/
import io,os,shutil,sys
sys.stdout.reconfigure(encoding='utf-8')
SRC='claude-startup/index.html'; OUT=os.path.abspath(sys.argv[1]) if len(sys.argv)>1 else os.path.expanduser('~/.claude/my-plugins/sunflower-startup/play.html')
h=io.open(SRC,encoding='utf-8',newline='').read()
def R(a,b):
    global h
    assert h.count(a)==1,(h.count(a),a[:80]); h=h.replace(a,b)
R('<title>Claude 开屏动画</title>','<title>开屏动画</title>')
R('</style>\n</head>','  #curtain { position: fixed; inset: 0; z-index: 2147483600; display: grid; place-items: center; background: #0B0C15; color: #F6EADB; font: 400 16px/1.7 "Microsoft YaHei UI", system-ui, sans-serif; opacity: 0; pointer-events: none; transition: opacity .5s ease; }\n  #tip { top: 66%; }\n  #curtain.on { opacity: 1; pointer-events: auto; }\n</style>\n</head>')
R('  <button type="button" id="replay">再播一遍</button>\n','')      # 往下走只有点「Claude」艺术字这一条路
R('点「Claude」进入主页面<br>也可以点点她的头、书、头发、裙子和靴子','点「Claude」走近她<br>也可以先点点她的头、书、头发、裙子和靴子')
R('aria-label="进入主页面"></button>','aria-label="走近她"></button>\n<div id="curtain" aria-live="polite"></div>')
R('choose: true,        // 最后一个词由你来选','choose: true,        // 最后一个词由你来选\n  autoPick: 4000,      // 四秒没选就替你选')
# 动作片单独放一个文件：在别的线程里读，开场不卡
k=h.index('<!-- 她的动作片 film.js'); h=h[:k]+'<script src="film.js" async></script>\n'+h[h.index('</script>',k)+10:]
shutil.copyfile('claude-startup/film.js',os.path.join(os.path.dirname(OUT),'film.js'))
i=h.rindex('<script>'); j=h.index('</script>',i)+9
h=h[:i]+"""<script>
(function () {
  var again = document.getElementById('again'), tip = document.getElementById('tip'), curtain = document.getElementById('curtain')
  /* 时区改了：告诉启动器记下来（看窗口标题），下次带着来；时段变了就直接到海报，看着天色重新亮起来 */
  zoneClock(SETTINGS, function (period, zone, changed) { document.title = '开屏动画 · tz=' + zone + ' · 播放中'; if (changed) relight() })
  function relight() { at = 'play'; again.classList.remove('on'); var p = ClaudeStartup.play(SETTINGS); p.then(landed); p.controller.loaded.then(function () { p.controller.skip() }) }
  /* 停在海报、停在半边脸，都一直等着；往下走只有点「Claude」艺术字这一条路，没有倒计时，按键也不算 */
  var at = 'play', done = false, touched = 0
  /** 拉黑，关窗口，后面就是真正的 Claude */
  function out() {
    if (done) return
    done = true; curtain.classList.add('on')
    setTimeout(function () {
      window.close()
      setTimeout(function () { curtain.textContent = '可以关掉这个窗口了（Alt + F4）' }, 800)
    }, 540)
  }
  /** 启动器看窗口标题：带上模型的名字，它会记下来交给 Claude */
  function pick(id, sure) { document.title = '开屏动画 · ' + id + (sure ? '!' : '') + ' · 播放中' }      // 带「!」：套餐里没有，但确认过要用
  /** 启动器把套餐写在网址的 # 后面：#plan=Pro&no=fable */
  var q = new URLSearchParams(location.hash.slice(1)), ids = function (k) { return (q.get(k) || '').split(',').filter(function (x) { return /^(haiku|sonnet|opus|fable)$/.test(x) }) }
  var plan = { name: (q.get('plan') || '当前').replace(/[^\\w\\u4e00-\\u9fff ]/g, '').slice(0, 20), no: ids('no'), paid: ids('paid') }
  /** 镜头推近她的眼睛，半边脸从黑里勾出来 */
  function near() {
    if (at !== 'poster') return
    at = 'going'; again.classList.remove('on')
    var c = window.ClaudeStartup && ClaudeStartup.current()
    if (!c || !window.ClaudeHome) { out(); return }
    var late = setTimeout(out, 9000)          // 万一没走到，也照样进去
    c.leave().then(function (ok) {
      if (!ok) { out(); return }
      return ClaudeHome.open({ name: SETTINGS.name, time: SETTINGS.time, zone: SETTINGS.zone, logo: ClaudeStartup.titleArt(), gate: { enter: out, pick: pick, plan: plan } }).ready.then(function () { clearTimeout(late); at = 'face'; setTimeout(c.park, 900) })
    }).catch(function (e) { console.error(e); out() })
  }
  window.addEventListener('claude-startup:touch', function () { if (++touched === 3) tip.classList.add('done') })
  document.getElementById('enter').addEventListener('click', near)
  setTimeout(function () { if (at === 'play') out() }, 90000)      // 出了什么岔子也不会一直挡着
  function landed() { at = 'poster'; again.classList.add('on') }
  try { ClaudeStartup.play(SETTINGS).then(landed, out) } catch (e) { console.error(e); out() }
  /* 第一帧画好了，告诉启动器可以露出来 */
  requestAnimationFrame(function () { requestAnimationFrame(function () { document.title = '开屏动画 · 播放中' }) })
})()
</script>"""+h[j:]
io.open(OUT,'w',encoding='utf-8',newline='').write(h); print('写好了',OUT,round(len(h)/1048576,1),'MB')
