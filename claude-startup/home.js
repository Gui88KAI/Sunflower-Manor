/* 主页面（展示版）：左边是 Claude 娘的半边脸，被屏幕边切掉一半；右边是对话框、选模型、书签。
   ClaudeHome.open({ name, time, onBack })。给 gate: { enter, pick, plan } 就是当大门用：只留打招呼和选模型，按「进入 Claude」走进真的程序。
   plan: { name, no: [], paid: [] } 是套餐：no 里的模型标「不建议选」，要点两下才算选；paid 里的标「另扣用量额度」。
   对话和书签里的内容都是样子，没有接真的模型。
   进来时先有光在黑里一笔一笔把她勾出来，线里慢慢透出画，睫毛抬起来，眼睛亮了。
   脸是一张整画加三小块眼睛（半睁、快闭上、闭着），还有一张线稿和它的先后次序。瞳孔跟着鼠标挪几个像素，头发轻轻飘，其他地方不动。 */
(function () {
  'use strict'
  var TAU = Math.PI * 2, calm = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v }
  function lerp(a, b, k) { return a + (b - a) * k }
  function smooth(a, b, v) { var k = clamp((v - a) / (b - a), 0, 1); return k * k * (3 - 2 * k) }

  var BOOKS = [
    { id: 'skill', name: '技能', say: '她会做的事', list: [['演示文稿', '从大纲排到成稿'], ['文档', '写、改、批注 Word'], ['表格', '整理数据，算公式'], ['PDF', '合并、拆分、填表'], ['图表', '把数字画清楚'], ['深入调研', '查多处来源，写成报告']] },
    { id: 'tool', name: '工具', say: '她手边的东西', list: [['读写文件', '在你给的文件夹里'], ['运行命令', '跑脚本，看结果'], ['浏览网页', '查资料，核对出处'], ['操作应用', '你同意以后才动'], ['定时任务', '到点自己做']] },
    { id: 'link', name: '连接', say: '她能走到的地方', list: [['记忆库', '你的笔记，只读'], ['代码仓库', '看改动，提交合并'], ['日历', '排时间，查空档'], ['邮件', '起草，等你点发送'], ['云盘', '找文件，存成品']] }
  ]
  var STARTS = ['把今天的笔记理成一页', '给项目想一个开场', '这段代码为什么报错']
  var CSS = `
#claude-home { position: fixed; inset: 0; z-index: 2147483002; overflow: hidden; color: var(--ink); background: var(--ground); font: 400 16px/1.7 "Microsoft YaHei UI", "PingFang SC", "Noto Sans SC", system-ui, sans-serif; opacity: 0; transition: opacity .7s ease; --gold: #F3C069; --line: rgba(243,192,105,.34); }
#claude-home.on { opacity: 1; }
#claude-home * { box-sizing: border-box; }
#claude-home button, #claude-home input { font: inherit; color: inherit; }
#claude-home button { background: none; border: 0; cursor: pointer; }
#claude-home :focus-visible { outline: 2px solid var(--gold); outline-offset: 3px; border-radius: 4px; }
.ch-sky { position: absolute; inset: -3%; background-size: cover; background-position: 60% 40%; opacity: 0; transition: opacity 3s ease 2s; }
#claude-home.woke .ch-sky { opacity: .34; }
.ch-dim { position: absolute; inset: 0; background: linear-gradient(90deg, var(--ground) 0%, color-mix(in srgb, var(--ground) 90%, transparent) 46%, color-mix(in srgb, var(--ground) 58%, transparent) 100%); }
.ch-dust, .ch-face { position: absolute; top: 0; height: 100%; }
.ch-dust { left: 0; width: 100%; pointer-events: none; }
.ch-face { left: 0; width: 62%; transition: opacity .6s ease; }
#claude-home[data-view="book"] .ch-face { opacity: .5; }
.ch-top { position: absolute; left: 47%; right: 4.6%; top: 4.6%; display: flex; align-items: center; gap: 30px; }
.ch-logo { padding: 4px 2px; line-height: 0; }
.ch-logo img { height: 66px; width: auto; display: block; }
.ch-logo b { font: 500 30px/1.2 "Claude Startup Serif", "Noto Serif SC", Georgia, serif; color: var(--gold); letter-spacing: .05em; }
.ch-marks { display: flex; gap: 6px; margin-left: auto; }
.ch-marks button { position: relative; padding: 9px 15px 13px; font-size: 15px; letter-spacing: .08em; opacity: .84; }
.ch-marks button::after { content: ""; position: absolute; left: 50%; bottom: 3px; width: 0; height: 2px; background: var(--gold); transition: width .35s ease, left .35s ease; }
.ch-marks button:hover, .ch-marks button[aria-pressed="true"] { opacity: 1; }
.ch-marks button:hover::after, .ch-marks button[aria-pressed="true"]::after { left: 15px; width: calc(100% - 30px); }
.ch-view { position: absolute; left: 47%; right: 4.6%; top: 15%; bottom: 7%; opacity: 0; visibility: hidden; transform: translateY(14px); transition: opacity .45s ease, transform .55s cubic-bezier(.2,.7,.2,1), visibility 0s .5s; }
.ch-view.on { opacity: 1; visibility: visible; transform: none; transition: opacity .55s ease .12s, transform .7s cubic-bezier(.2,.7,.2,1) .12s, visibility 0s; }
.ch-view h1, .ch-view h2 { font-family: "Claude Startup Serif", "Noto Serif SC", "Source Han Serif SC", "Songti SC", "STSong", serif; font-weight: 500; margin: 0; text-wrap: balance; }
.ch-home { display: flex; flex-direction: column; justify-content: center; }
.ch-home h1 { position: relative; font-size: clamp(34px, 4.1vw, 70px); line-height: 1.28; letter-spacing: .02em; }
.ch-home h1 span { display: block; }
.ch-home h1 .ln { color: var(--ground); -webkit-text-stroke: 2.4px var(--gold); paint-order: stroke fill; position: absolute; inset: 0; }
.ch-intro h1 .ln { animation: ch-wipe 1.1s cubic-bezier(.3,.1,.2,1) 1.7s both, ch-out 1.2s ease 3.1s forwards; }
.ch-intro h1 .in { animation: ch-wipe 1.5s cubic-bezier(.3,.1,.2,1) 2.5s both, ch-clear 1.5s ease 2.5s both; }
#claude-home:not(.ch-intro) h1 .ln { display: none; }
@keyframes ch-wipe { from { -webkit-mask-position: 100% 0; mask-position: 100% 0; } to { -webkit-mask-position: 0 0; mask-position: 0 0; } }
.ch-intro h1 span { -webkit-mask: linear-gradient(90deg, #000 40%, transparent 60%) 0 0 / 260% 100% no-repeat; mask: linear-gradient(90deg, #000 40%, transparent 60%) 0 0 / 260% 100% no-repeat; }
@keyframes ch-clear { from { filter: blur(9px); opacity: 0; } to { filter: blur(0); opacity: 1; } }
@keyframes ch-out { to { opacity: 0; } }
.ch-streak { position: absolute; left: 0; top: 50%; width: 46%; height: 2px; pointer-events: none; opacity: 0; background: linear-gradient(90deg, transparent, rgba(255,206,128,.55) 70%, #FFF3D6 97%, transparent); }
.ch-streak::after { content: ""; position: absolute; right: -14px; top: -34px; width: 90px; height: 70px; background: radial-gradient(closest-side, rgba(255,226,170,.75), rgba(255,190,96,.18) 45%, transparent); }
.ch-intro .ch-streak { animation: ch-streak 1.35s cubic-bezier(.45,.05,.3,1) 1.55s both; }
@keyframes ch-streak { 0% { transform: translateX(-60%); opacity: 0; } 18% { opacity: 1; } 78% { opacity: 1; } 100% { transform: translateX(185%); opacity: 0; } }
.ch-intro .ch-top, .ch-intro .ch-ask, .ch-intro .ch-starts, .ch-intro .ch-foot { animation: ch-rise .9s ease both; }
.ch-intro .ch-top { animation-delay: .3s; } .ch-intro .ch-ask { animation-delay: 1.0s; } .ch-intro .ch-starts { animation-delay: 1.25s; } .ch-intro .ch-foot { animation-delay: 1.4s; }
@keyframes ch-rise { from { opacity: 0; } }
.ch-ask { margin-top: 5.5vh; border: 1px solid var(--line); border-radius: 14px; background: color-mix(in srgb, var(--ground) 72%, transparent); transition: border-color .3s ease, box-shadow .3s ease; }
.ch-ask:focus-within { border-color: var(--gold); box-shadow: 0 0 34px rgba(243,176,84,.20); }
.ch-ask input { display: block; width: 100%; padding: 20px 22px 8px; background: none; border: 0; outline: 0; font-size: 18px; }
.ch-ask input:focus-visible { outline: 0 !important; }
.ch-ask input::placeholder { color: color-mix(in srgb, var(--ink) 66%, transparent); }
.ch-row { display: flex; align-items: center; justify-content: space-between; padding: 6px 10px 10px 12px; }
.ch-chip { display: flex; align-items: center; gap: 8px; padding: 4px 14px 4px 4px; border-radius: 10px; }
.ch-chip:hover { background: rgba(243,192,105,.12); }
.ch-chip canvas { width: 44px; height: 44px; }
.ch-chip span { font-size: 15px; } .ch-chip small { font-size: 14px; opacity: .78; margin-left: 6px; }
.ch-send { width: 44px; height: 44px; border-radius: 10px; }
#claude-home .ch-send { background: var(--gold); color: #2A1608; font-size: 20px; }
#claude-home .ch-send:hover { background: #FFD98F; }
.ch-gate { display: flex; align-items: center; gap: 30px; margin-top: 5.5vh; --serif: "Claude Startup Serif", "Noto Serif SC", "Source Han Serif SC", "Songti SC", "STSong", serif; }
.ch-gate .ch-chip { padding: 8px 24px 8px 10px; border-radius: 4px; transition: background .4s ease; }
.ch-gate .ch-chip canvas { width: 72px; height: 72px; } .ch-gate .ch-chip span { font: 500 20px/1.5 var(--serif); letter-spacing: .06em; text-align: left; } .ch-gate .ch-chip small { display: block; margin: 0; font: 400 15px/1.5 var(--serif); letter-spacing: .04em; color: var(--gold); opacity: .9; }
/* 走进去的门：双线金框、四角菱花，字和页首的「Claude」是同一套鎏金花体 */
.ch-go { position: relative; display: flex; align-items: center; gap: 16px; height: 82px; padding: 0 40px 0 38px; isolation: isolate; clip-path: polygon(11px 0, calc(100% - 11px) 0, 100% 11px, 100% calc(100% - 11px), calc(100% - 11px) 100%, 11px 100%, 0 calc(100% - 11px), 0 11px); }
#claude-home .ch-go { background: radial-gradient(120% 150% at 50% 120%, rgba(243,192,105,.26), rgba(243,192,105,.05) 60%, rgba(243,192,105,0) 78%); transition: background .5s ease; }
.ch-go::before, .ch-go::after { content: ""; position: absolute; pointer-events: none; }
.ch-go::before { inset: 0; border: 1px solid rgba(243,192,105,.85); outline: 1px solid rgba(243,192,105,.32); outline-offset: -6px; clip-path: polygon(11px 0, calc(100% - 11px) 0, 100% 11px, 100% calc(100% - 11px), calc(100% - 11px) 100%, 11px 100%, 0 calc(100% - 11px), 0 11px);
  background: linear-gradient(45deg, var(--gold) 8px, transparent 8.6px) 0 100% / 50% 50% no-repeat, linear-gradient(-45deg, var(--gold) 8px, transparent 8.6px) 100% 100% / 50% 50% no-repeat, linear-gradient(135deg, var(--gold) 8px, transparent 8.6px) 0 0 / 50% 50% no-repeat, linear-gradient(-135deg, var(--gold) 8px, transparent 8.6px) 100% 0 / 50% 50% no-repeat; }
.ch-go::after { inset: 1px; background: linear-gradient(100deg, transparent 38%, rgba(255,240,205,.30) 50%, transparent 62%) 130% 0 / 260% 100% no-repeat; animation: ch-shine 6.5s ease-in-out 3.4s infinite; }
@keyframes ch-shine { 0% { background-position: 130% 0; } 34%, 100% { background-position: -60% 0; } }
.ch-go span { font: 600 27px/1 var(--serif); letter-spacing: .24em; background: linear-gradient(180deg, #FFF3D2 8%, #F6C872 46%, #C98A35 78%, #F3C069); -webkit-background-clip: text; background-clip: text; color: transparent; filter: drop-shadow(0 1px 0 rgba(40,18,4,.8)); }
.ch-go img { height: 58px; width: auto; display: block; margin-top: 3px; } .ch-go b { font: 600 30px/1 var(--serif); color: var(--gold); }
#claude-home .ch-go:hover, #claude-home .ch-go:focus-visible { background: radial-gradient(120% 150% at 50% 120%, rgba(243,192,105,.50), rgba(243,192,105,.14) 62%, rgba(243,192,105,.04) 90%); }
.ch-intro .ch-gate { animation: ch-rise .9s ease 1.0s both; }
.ch-starts { display: flex; flex-wrap: wrap; gap: 4px 26px; margin-top: 20px; }
.ch-starts button { padding: 8px 0; font-size: 15px; opacity: .86; text-align: left; }
.ch-starts button:hover { opacity: 1; color: var(--gold); }
.ch-say { min-height: 56px; margin: 18px 0 0; font-size: 16px; max-width: 34em; }
.ch-models { display: flex; flex-direction: column; }
.ch-models h2 { font-size: clamp(24px, 2.3vw, 38px); }
.ch-set { flex: 1; min-height: 0; display: grid; grid-template-columns: repeat(4, 1fr); margin-top: 3.4vh; transition: grid-template-columns .7s cubic-bezier(.2,.75,.2,1); }
.ch-set button { position: relative; padding: 0; min-width: 0; text-align: left; overflow: hidden; border-left: 1px solid var(--line); }
.ch-set button:last-child { border-right: 1px solid var(--line); }
.ch-set canvas { position: absolute; left: 0; top: 0; width: 100%; height: 72%; opacity: .5; transition: opacity .5s ease; }
.ch-set button.lit canvas { opacity: 1; }
.ch-cap { position: absolute; left: 18px; right: 8px; bottom: 0; height: 28%; white-space: nowrap; }
.ch-cap b { display: block; font: 500 clamp(22px, 2.1vw, 34px)/1.25 "Claude Startup Serif", "Noto Serif SC", Georgia, serif; }
.ch-cap small { font-size: .62em; margin-left: .35em; opacity: 0; transition: opacity .3s ease; } .ch-set button.lit .ch-cap small { opacity: .85; }
.ch-cap i { display: block; font-style: normal; font-size: 15px; color: var(--gold); }
.ch-cap p { margin: 8px 0 0; font-size: 15px; line-height: 1.6; opacity: 0; transition: opacity .3s ease; }
.ch-set button.lit .ch-cap p { opacity: 1; transition: opacity .5s ease .3s; }
.ch-set button.no canvas { opacity: .26; } .ch-set button.no.lit canvas { opacity: .6; }
.ch-cap em { font-style: normal; font-size: 13px; margin-left: .7em; padding: 1px 8px; border-radius: 6px; color: #FFC27A; background: rgba(226,142,66,.18); }
.ch-set button[aria-checked="true"] { background: linear-gradient(0deg, rgba(243,192,105,.16), rgba(243,192,105,0) 60%); }
.ch-book h2 { font-size: clamp(26px, 2.7vw, 44px); }
.ch-book ul { list-style: none; margin: 3.4vh 0 0; padding: 0; display: grid; grid-template-columns: 1fr 1fr; column-gap: 48px; }
.ch-book li { padding: 15px 0; border-bottom: 1px solid var(--line); }
.ch-book li b { display: block; font-weight: 600; font-size: 17px; } .ch-book li span { font-size: 15px; opacity: .82; }
.ch-foot { position: absolute; left: 47%; bottom: 2.4%; margin: 0; font: 400 15px/1.6 "Claude Startup Serif", "Noto Serif SC", "Source Han Serif SC", "Songti SC", serif; letter-spacing: .06em; opacity: .7; }
@media (max-width: 760px) {
  .ch-face { width: 100%; height: 46%; -webkit-mask-image: linear-gradient(#000 62%, transparent); mask-image: linear-gradient(#000 62%, transparent); }
  .ch-top { left: 5.2%; right: 5.2%; top: 12px; gap: 10px; } .ch-logo img { height: 34px; } .ch-marks button { padding: 9px 8px 12px; }
  .ch-view, .ch-models { width: auto; left: 5.2%; right: 5.2%; top: 42%; bottom: 44px; } .ch-foot { left: 5.2%; } .ch-home { justify-content: flex-start; } .ch-home h1 { font-size: 32px; } .ch-ask { margin-top: 18px; }
  .ch-set { grid-template-columns: 1fr 1fr !important; } .ch-set button { border-top: 1px solid var(--line); } .ch-cap p { display: none; } .ch-cap { height: 34%; } .ch-set canvas { height: 66%; }
  .ch-book { overflow: auto; } .ch-book ul { grid-template-columns: 1fr; }
}
@media (prefers-reduced-motion: reduce) { #claude-home *, #claude-home { transition-duration: .01s !important; transition-delay: 0s !important; } }`

  var FRAG = `#version 300 es
precision highp float;
uniform sampler2D uPaint, uEyes, uLine, uOrder, uFlow;
uniform vec4 uLamp, uTail;   // 描金边的灯：在图的哪儿、多亮、金光流到哪儿了；uTail 拖在后面的那盏
uniform vec2 uRes, uLook;
uniform vec4 uFit, uEye, uEyesAt, uKnot;   // uFit：图放在画布哪里 [x, y, 宽, 高]；uEye：瞳孔中心、半径、眼眶半高；uEyesAt：三小块眼睛盖在哪；uKnot：花的中心和大小（硬的，不飘）
uniform vec3 uLight, uSky, uGold, uGround;
uniform float uT, uLid, uDraw, uFill, uWake, uShow;   // uLid：0 睁着，1 半睁，2 快闭上，3 闭着；uDraw：线勾到哪儿；uFill：画透出来多少
out vec4 o;
vec3 lid(float n, vec2 h) { return textureLod(uEyes, vec2(h.x, (clamp(h.y, .006, .994) + n) / 3.), 0.).rgb; }
/* 这一段线和灯差多少才算正横着：0 是正横着，最亮，像灯照在一根金丝上 */
float across(vec2 d, vec2 along) { return dot(along, normalize(normalize(vec3(d, .42)) + vec3(0., 0., 1.)).xy); }
vec3 gilt(float v) { return mix(vec3(1., .60, .20), vec3(1., .86, .54), clamp(v * .8, 0., 1.)) * v; }
void main() {
  vec2 f = vec2(gl_FragCoord.x, uRes.y - gl_FragCoord.y), p = (f - uFit.xy) / uFit.zw;
  if (p.x < 0. || p.x > 1. || p.y < 0. || p.y > 1.) discard;
  float asp = uFit.w / uFit.z;
  /* 头发轻轻飘：离脸越远动得越多；花是硬的 */
  float far = smoothstep(.42, .75, length((p - vec2(.42, .52)) * vec2(1., .8)));
  far *= smoothstep(uKnot.z, uKnot.z * 1.6, length((p - uKnot.xy) * vec2(1., asp)));
  vec2 q = p + far * vec2(sin(uT * .9 + p.y * 7.) * .0022 + sin(uT * 1.7 + p.y * 13.) * .0009, cos(uT * .8 + p.x * 6.) * .0014);
  /* 瞳孔在眼眶里挪：只动眼白以内，睫毛和眼皮不动 */
  float open = 1. - clamp(uLid / 1.6, 0., 1.);
  vec2 e = (p - uEye.xy) * vec2(1., asp);
  float in1 = smoothstep(1., .42, length(e / vec2(uEye.z * 1.9, uEye.w)));
  vec2 look = uLook * vec2(1., 1. / asp) * uEye.z * .13 * in1 * open;
  vec3 col = texture(uPaint, q - look).rgb;
  /* 眼皮：在画好的几张之间走，不拉伸 */
  if (uLid > 0.) {
    vec2 h = (p - uEyesAt.xy) / uEyesAt.zw, m = min(h, 1. - h);
    float k = smoothstep(0., .14, min(m.x, m.y));
    if (k > 0.) { float n = min(floor(uLid), 2.), r = smoothstep(.12, .88, uLid - n); col = mix(col, mix(n < .5 ? col : lid(n - 1., h), lid(n, h), r), k); }
  }
  float iris = smoothstep(1., .72, length(e - look * vec2(1., asp)) / uEye.z) * open;
  float down = smoothstep(-.5, 1., (e.y - look.y) / uEye.z);
  col += (uSky * down * (.16 + .05 * sin(uT * 1.1 + e.x * 60.)) + uGold * (down * .16 + .05) * (1. + .22 * sin(uT * .8)) + uGold * uWake * .30) * iris * smoothstep(.06, .4, dot(col, vec3(.3, .59, .11)));
  /* 压暗：只有眼睛周围留着光，其余沉进夜里；发丝和金饰上的亮边留住 */
  vec2 w = (p - uEye.xy - vec2(.02, .01)) * vec2(1., asp * .86);
  float pool = exp(-dot(w, w) * 5.2), L0 = dot(col, vec3(.3, .59, .11)), gloss = smoothstep(.42, .80, L0) * smoothstep(.10, .45, col.r - col.b);
  float pale = smoothstep(.62, .40, (max(col.r, max(col.g, col.b)) - min(col.r, min(col.g, col.b))) / max(max(col.r, col.g), .001)) * smoothstep(.22, .45, L0);      // 皮肤和白流苏
  col *= pow(max(L0, .001), .40) * 1.30 * mix(.40, 1.06, max(pool, gloss * .85)) * mix(vec3(1.), vec3(.99, 1.03, 1.13), pale);
  col += uSky * pow(1. - L0, 2.) * (1. - pool) * .030;
  col *= mix(vec3(.90, .93, 1.10), vec3(1.), max(pool, gloss)) * mix(vec3(1.), uLight, .7);
  float L = dot(col, vec3(.3, .59, .11));
  float n = textureLod(uOrder, q, 0.).r, fill = 1.;
  vec3 ink = vec3(0.);
  if (uFill < 1.) {
    /* 线：按次序一笔一笔亮起来，笔尖最亮；画从外往眼睛那里慢慢透出来 */
    float l = texture(uLine, q).r, halo = textureLod(uLine, q, 4.).r;
    float on = smoothstep(n, n + .035, uDraw), tip = exp(-abs(uDraw - n) * 34.) * step(uDraw, 1.12);
    fill = smoothstep(0., .9, uFill * 1.9 - smoothstep(.62, .04, length(e)) * .75 - textureLod(uOrder, p, 6.).r * .25);
    ink = uGold * (l * 1.05 + halo * .62) * on * (1. - uFill) + (uGold * .6 + .4) * (l + halo * .8) * tip * 1.2;
  }
  /* 醒了以后，描线的金边跟着鼠标流：近处的线亮，线上最亮的那一段总是横着灯的，灯一挪，金光就顺着线滑过去。和窗口里的半边脸（插件/启动器/Face.cs）是同一套算法，改一处要改两处 */
  if (uLamp.z > .002) {
    vec2 F = texture(uFlow, q).gb; float rise = sqrt(max(.0004, 1. - F.x)); vec2 along = normalize(vec2((F.y * 2. - 1.) * .5 / rise, rise));
    vec2 d = (uLamp.xy - q) * vec2(1., asp), b = (uTail.xy - q) * vec2(1., asp); float k = across(d, along), j = across(b, along);
    float near = (exp(-dot(d, d) * 7.) + .13) * uLamp.z, after = exp(-dot(b, b) * 7.) * uTail.z;
    float hot = near * (.42 + .70 * exp(-k * k * 40.) + .85 * exp(-k * k * 400.)) + after * (.20 + .55 * exp(-j * j * 80.));
    float run = .5 + .5 * sin(n * 13. - uLamp.w);      // 顺着每一笔，从头往尾一段一段地流
    ink += gilt(hot * (.55 + .85 * run * run) * (textureLod(uLine, q, 0.).r * 1.15 + textureLod(uLine, q, 2.4).r * .38)) * uFill;
  }
  vec2 z = (p - uEye.xy) * vec2(1., asp) / vec2(.20, .115);
  ink *= 1. - smoothstep(1.15, .85, length(z)) * open;      // 线稿里眼睛是闭着的，睁开以后这一块的线就不要了
  vec3 c = col * fill * mix(.45, 1., uFill);
  c += uGround * (1. - smoothstep(0., .20, L)) * fill;
  float edge = 1. - smoothstep(.70, 1., p.x + (p.y - .5) * .06);
  float al = clamp(max(fill, max(ink.r, ink.g) * 1.2), 0., 1.) * edge;
  o = vec4((c + ink) * edge, al) * uShow;
}`

  function makeFace(canvas, art) {
    var gl = canvas.getContext('webgl2', { alpha: true, premultipliedAlpha: true, antialias: false })
    function load(u) { return new Promise(function (y, n) { var i = new Image(); i.onload = function () { y(i) }; i.onerror = n; i.src = u }) }
    var ready = Promise.all([art.paint, art.eyes, art.line, art.order, art.flow].map(load)), im = null, loc = {}, prog, wide = 0
    ready.then(function (l) {
      im = l
      if (!gl) return
      prog = gl.createProgram()
      ;[[gl.VERTEX_SHADER, '#version 300 es\nvoid main(){gl_Position=vec4(gl_VertexID==1?3.:-1.,gl_VertexID==2?3.:-1.,0.,1.);}'], [gl.FRAGMENT_SHADER, FRAG]].forEach(function (s) { var h = gl.createShader(s[0]); gl.shaderSource(h, s[1]); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(h)); gl.attachShader(prog, h) })
      gl.linkProgram(prog); gl.useProgram(prog)
      l.forEach(function (i, n) {
        gl.activeTexture(gl.TEXTURE0 + n); gl.bindTexture(gl.TEXTURE_2D, gl.createTexture()); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, i)
        if (n !== 1) gl.generateMipmap(gl.TEXTURE_2D)
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, n !== 1 ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE)
      })
      ;['uPaint', 'uEyes', 'uLine', 'uOrder', 'uRes', 'uLook', 'uFit', 'uEye', 'uEyesAt', 'uKnot', 'uLight', 'uSky', 'uGold', 'uGround', 'uT', 'uLid', 'uDraw', 'uFill', 'uWake', 'uShow', 'uFlow', 'uLamp', 'uTail'].forEach(function (n) { loc[n] = gl.getUniformLocation(prog, n) })
      ;['uPaint', 'uEyes', 'uLine', 'uOrder', 'uFlow'].forEach(function (n, i) { gl.uniform1i(loc[n], i) })
    })
    var info = gl && gl.getExtension('WEBGL_debug_renderer_info')
    return {
      ready: ready,
      slow: !gl || !!info && /Basic Render|SwiftShader|llvmpipe|Software/i.test(gl.getParameter(info.UNMASKED_RENDERER_WEBGL)),      // 没有显卡，由处理器代画
      lose: function () { var x = gl && gl.getExtension('WEBGL_lose_context'); if (x) x.loseContext() },
      draw: function (s) {
        if (!im) return
        /* 画布只留脸那么宽，少算没用的地方 */
        var small = innerWidth <= 760, ch = canvas.clientHeight, cw = Math.ceil(Math.max(ch * 1.12 * im[0].width / im[0].height, small ? innerWidth : 0))
        if (cw !== wide) { wide = cw; canvas.style.width = cw + 'px' }
        var d = Math.min(window.devicePixelRatio || 1, 2), w = Math.round(canvas.clientWidth * d), h = Math.round(canvas.clientHeight * d)
        if (!w || !h) return
        if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h }
        /* 贴着屏幕左边，脸从鼻梁切开；眼睛落在画面高度的四成处。整张脸跟着鼠标挪几个像素，不变形 */
        var ar = im[0].width / im[0].height, H = Math.max(h * 1.12, small ? w * 1.02 / ar : 0), W = H * ar, x = -0.014 * W - s.lx * 0.004 * W, y = clamp(h * 0.43 - art.eye[1] * H - s.ly * 0.004 * H, h - H, 0)
        s.fit = [x / d, y / d, W / d, H / d]; s.at = { x: (x + art.eye[0] * W) / d, y: (y + art.eye[1] * H) / d }
        if (!gl) { var g = canvas.getContext('2d'), E = art.eyesAt, n = Math.round(s.lid); g.clearRect(0, 0, w, h); g.globalAlpha = s.fill; g.drawImage(im[0], x, y, W, H); if (n) g.drawImage(im[1], 0, (n - 1) * im[1].height / 3, im[1].width, im[1].height / 3, x + E[0] * W, y + E[1] * H, E[2] * W, E[3] * H); return }
        gl.viewport(0, 0, w, h); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT)
        gl.uniform2f(loc.uRes, w, h); gl.uniform2f(loc.uLook, s.lx, s.ly); gl.uniform4f(loc.uFit, x, y, W, H); gl.uniform4fv(loc.uEye, art.eye); gl.uniform4fv(loc.uEyesAt, art.eyesAt); gl.uniform4f(loc.uKnot, art.knot[0], art.knot[1], art.knot[2], 0)
        gl.uniform3fv(loc.uLight, s.light); gl.uniform3fv(loc.uSky, s.sky); gl.uniform3fv(loc.uGold, s.gold); gl.uniform3fv(loc.uGround, s.ground); gl.uniform1f(loc.uT, s.t); gl.uniform1f(loc.uLid, s.lid); gl.uniform1f(loc.uShow, 1); gl.uniform1f(loc.uDraw, s.draw); gl.uniform1f(loc.uFill, s.fill); gl.uniform1f(loc.uWake, s.wake); gl.uniform4fv(loc.uLamp, s.lamp); gl.uniform4fv(loc.uTail, s.tail)
        gl.drawArrays(gl.TRIANGLES, 0, 3)
      }
    }
  }

  var TONE = { dawn: [1.08, 0.98, 0.98], day: [1.06, 1.06, 1.04], dusk: [1.10, 0.92, 0.84], night: [0.94, 0.97, 1.08] }
  var SKYLIGHT = { dawn: [1, 0.62, 0.45], day: [0.45, 0.72, 1], dusk: [1, 0.50, 0.28], night: [0.40, 0.52, 1] }
  var HELLO = { dawn: '早上好', day: '你好', dusk: '傍晚好', night: '晚上好' }
  var current = null

  function open(o) {
    if (current) return current
    var look = window.ClaudeStartup ? ClaudeStartup.look(o.time, o.zone) : { time: 'night', ink: '#F6EADB', ground: '#0B0C15' }, M = ClaudeModels.list
    if (!document.getElementById('claude-home-css')) { var st = document.createElement('style'); st.id = 'claude-home-css'; st.textContent = CSS; document.head.appendChild(st) }
    var picked = 'sonnet'
    try { picked = localStorage.getItem('claude-home:model') || picked } catch (e) { /* 存不了就算了 */ }
    if (!M.some(function (m) { return m.id === picked })) picked = 'sonnet'
    function E(tag, cls, html, up) { var n = document.createElement(tag); if (cls) n.className = cls; if (html != null) n.innerHTML = html; if (tag === 'button') n.type = 'button'; if (up) up.appendChild(n); return n }
    var root = E('div'); root.id = 'claude-home'; root.style.setProperty('--ink', look.ink); root.style.setProperty('--ground', look.ground)
    var sky = E('div', 'ch-sky', '', root); if (look.far) sky.style.backgroundImage = 'url(' + look.far + ')'
    E('div', 'ch-dim', '', root)
    var dust = E('canvas', 'ch-dust', null, root), faceCanvas = E('canvas', 'ch-face', null, root); faceCanvas.setAttribute('role', 'img'); faceCanvas.setAttribute('aria-label', 'Claude 娘看着你')
    /* 顶上：标题和三枚书签 */
    var gate = o.gate, top = E('header', 'ch-top', '', root), logo = E('button', 'ch-logo', o.logo ? '<img alt="Claude" src="' + o.logo + '">' : '<b>Claude</b>', top); logo.title = '回到海报'
    var marks = E('nav', 'ch-marks', '', top)
    if (!gate) BOOKS.forEach(function (b) { var n = E('button', '', b.name, marks); n.setAttribute('aria-pressed', 'false'); n.addEventListener('click', function () { show(view === 'book' && page === b.id ? 'home' : 'book', b.id) }) })
    /* 对话 */
    var home = E('main', 'ch-view ch-home', '', root)
    var h1 = E('h1', '', '', home)
    ;['in', 'ln'].forEach(function (c) { var n = E('span', c, '', h1); n.append(HELLO[look.time] + (o.name ? '，' + o.name : '') + '。', document.createElement('br'), '今天想一起做什么？'); if (c === 'ln') n.setAttribute('aria-hidden', 'true') })
    E('div', 'ch-streak', '', root)
    var ask = gate ? E('div', 'ch-gate', '', home) : E('form', 'ch-ask', '<input aria-label="想说的话" placeholder="写在这里" autocomplete="off"><div class="ch-row"></div>', home), input = ask.firstChild, row = gate ? ask : ask.lastChild
    var chip = E('button', 'ch-chip', '<canvas width="88" height="88"></canvas><span></span>', row); chip.addEventListener('click', function () { show('models') })
    var send = gate ? E('button', 'ch-go', '<span>进入</span>' + (o.logo ? '<img alt="Claude" src="' + o.logo + '">' : '<b>Claude</b>'), row) : E('button', 'ch-send', '↑', row)
    if (gate) { input = send; send.addEventListener('click', function () { gate.enter() }) } else { send.type = 'submit'; send.setAttribute('aria-label', '发送') }
    var starts = E('div', 'ch-starts', '', home); if (!gate) STARTS.forEach(function (t) { E('button', '', t, starts).addEventListener('click', function () { input.value = t; input.focus() }) })
    var say = E('p', 'ch-say', '', home); say.setAttribute('aria-live', 'polite')
    if (!gate) ask.addEventListener('submit', function (e) { e.preventDefault(); if (!input.value.trim()) { input.focus(); return } input.value = ''; mood = 1; blink(180); say.textContent = '我记下了。现在是展示版，还没有接上模型，接好以后我就能回答你。' })
    /* 选模型 */
    var models = E('section', 'ch-view ch-models', '<h2>选一个体裁，陪你写今天</h2><div class="ch-set" role="radiogroup" aria-label="选择模型"></div>', root), set = models.lastChild, hot = null
    var plan = gate && gate.plan || { name: '', no: [], paid: [] }, sure = null      // sure：套餐里没有、已经点过一下的那个
    M.forEach(function (m, i) {
      var no = plan.no.indexOf(m.id) >= 0, tag = no ? '不建议选' : plan.paid.indexOf(m.id) >= 0 ? '另扣用量额度' : ''
      var b = E('button', no ? 'no' : '', '<canvas></canvas><div class="ch-cap"><b>' + m.name + '<small>' + m.ver + '</small></b><i>' + m.cn + (tag && '<em>' + tag + '</em>') + '</i><p>' + (no ? '它不在 ' + plan.name + ' 套餐里，要先开用量额度，<br>你的账号没开，换过去会被拒绝。' : m.line + '<br>' + m.note) + '</p></div>', set)
      b.setAttribute('role', 'radio'); m.el = b; m.say = b.querySelector('p').innerHTML; m.cv = b.firstChild; m.k = 0; m.t0 = 0
      b.addEventListener('pointerenter', function (e) { if (e.pointerType !== 'touch') light(m) }); b.addEventListener('focus', function () { light(m) })
      b.addEventListener('click', function () { if (no && sure !== m) { sure = m; light(m); b.querySelector('p').innerHTML = '刚开好额度的话，再点一次试试。<br>点别的，或者按 Esc 退回去。'; return } if (gate) { gate.picked = m.id; gate.pick(m.id, no) } choose(m); mood = 1; blink(160); setTimeout(function () { if (view === 'models') show('home') }, calm ? 300 : 1100) })
      b.addEventListener('keydown', function (e) { var d = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key]; if (d) { e.preventDefault(); M[(i + d + 4) % 4].el.focus() } })
    })
    /* 书签页 */
    var book = E('section', 'ch-view ch-book', '<h2></h2><ul></ul>', root)
    E('p', 'ch-foot', gate ? '点图案换模型' : '展示版：能点能看，还没有接模型', root)

    var view = '', page = '', t = 0, last = 0, raf = 0, mood = 0, mouse = null
    var s = { t: 0, lx: 0, ly: 0, lid: calm ? 0 : 3, draw: calm ? 1.3 : 0, fill: calm ? 1 : 0, wake: 0, gold: [1, 0.72, 0.36], ground: [1, 3, 5].map(function (i) { return parseInt(look.ground.substr(i, 2), 16) / 255 }), light: TONE[look.time].slice(), sky: SKYLIGHT[look.time].slice(), at: null, fit: null, lamp: [0, 0, 0, 0], tail: [0, 0, 0, 0] }, lidTo = 0, blinkAt = 7, age = calm ? 99 : 0, tint = SKYLIGHT[look.time]
    /* 睁眼的过程：[第几秒, 眼皮在哪]，中间半睁的地方慢一点 */
    var WAKE = [[3.2, 3], [3.55, 2], [3.95, 1.25], [4.25, 0.95], [4.75, 0]]
    function waking(a) { for (var i = 0; i < WAKE.length; i++) if (a < WAKE[i][0]) return i ? lerp(WAKE[i - 1][1], WAKE[i][1], smooth(WAKE[i - 1][0], WAKE[i][0], a)) : 3; return 0 }
    function blink(ms) { if (age < 5) return; lidTo = 3; setTimeout(function () { lidTo = 0 }, ms) }
    function light(m) {
      if (sure && sure !== m) { sure.el.querySelector('p').innerHTML = sure.say; sure = null }
      if (hot === m) return
      hot = m; m.k = calm ? 1 : 0; m.t0 = t
      set.style.gridTemplateColumns = M.map(function (x) { return x === m ? '2.3fr' : '1fr' }).join(' ')
      M.forEach(function (x) { x.el.classList.toggle('lit', x === m); if (x !== m && x.k < 1) x.k = 1 })
      tint = m.tint
    }
    function choose(m) {
      picked = m.id
      try { localStorage.setItem('claude-home:model', m.id) } catch (e) { /* 存不了就算了 */ }
      M.forEach(function (x) { x.el.setAttribute('aria-checked', String(x === m)); x.el.tabIndex = x === m ? 0 : -1 })
      chip.lastChild.innerHTML = gate && !gate.picked ? '模型照旧<small>点这里换一个</small>' : m.name + ' ' + m.ver + '<small>' + m.cn + '</small>'      // 当大门用时，没点过就不改模型，也别写成选好了
      var g = chip.firstChild.getContext('2d'); g.clearRect(0, 0, 88, 88); ClaudeModels.draw(m.id, g, 88, 88, 1, 2.2, m.tint)
    }
    function show(v, id) {
      view = v; page = id || ''; root.dataset.view = v
      home.classList.toggle('on', v === 'home'); models.classList.toggle('on', v === 'models'); book.classList.toggle('on', v === 'book')
      ;[].forEach.call(marks.children, function (n, i) { n.setAttribute('aria-pressed', String(v === 'book' && BOOKS[i].id === id)) })
      var now = M.filter(function (m) { return m.id === picked })[0]
      if (v === 'models') { hot = null; light(now); now.el.focus({ preventScroll: true }) } else tint = SKYLIGHT[look.time]
      if (v === 'book') { var b = BOOKS.filter(function (x) { return x.id === id })[0]; book.firstChild.textContent = b.say; book.lastChild.innerHTML = b.list.map(function (x) { return '<li><b>' + x[0] + '</b><span>' + x[1] + '</span></li>' }).join('') }
    }
    function close() {
      if (!current) return
      current = null; cancelAnimationFrame(raf); root.classList.remove('on')
      window.removeEventListener('pointermove', move, true); window.removeEventListener('keydown', key, true)
      window.removeEventListener('pointerdown', wake, true); window.removeEventListener('focus', wake); window.removeEventListener('resize', wake)
      if (o.onBack) o.onBack()
      setTimeout(function () { root.remove(); face.lose() }, 700)
    }
    function move(e) { mouse = [e.clientX, e.clientY]; moved = performance.now(); wake() }
    function key(e) { wake(); if (e.key === 'Escape') { e.preventDefault(); if (view !== 'home') show('home'); else if (!gate) close() } }      // 当大门用时，往里走只有点「Claude」这一条路，按键不算
    logo.addEventListener('click', gate ? function () { gate.enter() } : close); if (gate) logo.title = '进入 Claude'
    window.addEventListener('pointermove', move, true); window.addEventListener('keydown', key, true)
    window.addEventListener('pointerdown', wake, true); window.addEventListener('focus', wake); window.addEventListener('resize', wake)

    /* 金色的流光，和开屏里的是一家 */
    var lines = []; for (var i = 0; i < 26; i++) lines.push([Math.random(), Math.random(), 0.4 + Math.random(), 0.06 + Math.random() * 0.12])
    function drawDust() {
      var d = Math.min(window.devicePixelRatio || 1, 2), w = Math.round(dust.clientWidth * d), h = Math.round(dust.clientHeight * d), g = dust.getContext('2d')
      if (dust.width !== w || dust.height !== h) { dust.width = w; dust.height = h }
      g.clearRect(0, 0, w, h); g.lineCap = 'round'
      lines.forEach(function (l) {
        var x = ((l[0] + t * 0.018 * l[2]) % 1.3 - 0.15) * w, y = l[1] * h - x * 0.10, n = l[3] * w, f = g.createLinearGradient(x - n, y + n * 0.10, x, y)
        f.addColorStop(0, 'rgba(255,196,104,0)'); f.addColorStop(1, 'rgba(255,220,150,' + 0.30 * l[2] + ')')
        g.strokeStyle = f; g.lineWidth = 1.2 * d * l[2]; g.beginPath(); g.moveTo(x - n, y + n * 0.10); g.lineTo(x, y); g.stroke()
      })
    }
    var face = makeFace(faceCanvas, window.ClaudeFace)
    /* 省着画：进场、鼠标在动、眨眼时画满；没人动就每秒 30 次（没有显卡的机器 20 次）；一分钟没人理就停住，动一下再醒 */
    var turn = false, touched = performance.now(), rest = face.slow ? 48 : 30
    /* 描金边的灯：像被弹簧拉着跟着鼠标，先快后慢；另一盏拖在后面，金光就拉长一截。鼠标停了九秒，灯自己慢慢转 */
    function Lamp() { this.x = 0.62; this.y = 0.3; this.u = this.v = 0 }
    Lamp.prototype.go = function (x, y, w, dt) { for (var n = Math.max(1, Math.ceil(dt / 0.008)), h = dt / n, i = 0; i < n; i++) { this.u += (w * w * (x - this.x) - 2 * w * this.u) * h; this.v += (w * w * (y - this.y) - 2 * w * this.v) * h; this.x += this.u * h; this.y += this.v * h } }
    function ease(a, b, dt, slow) { return b + (a - b) * Math.exp(-dt / slow) }
    var lamp = new Lamp(), tail = new Lamp(), moved = -1e5, chase = 0, swift = 0, toward = 1, wave = 0, power = 0
    function gild(at, dt, box) {
      if (!s.fit) return
      var mine = !!mouse && at - moved < 9000, F = s.fit; chase = ease(chase, mine ? 1 : 0, dt, mine ? 0.5 : 0.9)
      var x = mine ? Math.min(1.15, (mouse[0] - box.left - F[0]) / F[2]) : calm ? 0.62 : 0.60 + 0.24 * Math.sin(t * 0.21), y = mine ? (mouse[1] - box.top - F[1]) / F[3] : calm ? 0.30 : 0.36 + 0.20 * Math.sin(t * 0.155 + 1.3), pull = 1.6 + 7.4 * chase
      lamp.go(x, y, pull, dt); tail.go(x, y, pull * 0.36, dt)
      var speed = Math.min(1, Math.hypot(lamp.u, lamp.v * 1.333) / 1.1); swift = ease(swift, speed, dt, speed > swift ? 0.07 : 0.7); power = ease(power, mine ? 1 : 0.72, dt, 0.6)
      if (Math.abs(lamp.v) > 0.08) toward = ease(toward, lamp.v > 0 ? 1 : -1, dt, 0.3)
      if (!calm) wave = (wave + dt * (toward + lamp.v * 21)) % (Math.PI * 200)      // 往下挪就往下流，往上挪就往上流
      s.lamp = [lamp.x, lamp.y, power * (0.80 + 0.45 * swift), wave]; s.tail = [tail.x, tail.y, power * (0.45 + 0.75 * swift), 0]
    }
    function wake() { touched = performance.now(); if (!raf && current) { last = 0; raf = requestAnimationFrame(frame) } }
    function frame(at) {
      raf = requestAnimationFrame(frame)
      if (document.hidden) { last = 0; return }
      var idle = at - touched, busy = idle < 1200 || swift > 0.05 || age < 7 || s.lid > 0 || lidTo > 0 || (view === 'models' && hot && hot.k < 1)
      if (idle > 60000 && !busy) { cancelAnimationFrame(raf); raf = 0; return }
      if (last && at - last < (busy ? 15 : rest)) return
      var dt = last ? Math.min(0.1, (at - last) / 1000) : 0.016; last = at
      if (!calm) t += dt
      s.t = t
      /* 看鼠标；在选模型时看正亮着的那一幅；没动鼠标就看着你 */
      var to = [0, 0], f = faceCanvas.getBoundingClientRect(), p = view === 'models' && hot ? (function (r) { return [r.left + r.width / 2, r.top + r.height * 0.4] })(hot.el.getBoundingClientRect()) : mouse
      if (p && s.at) { var dx = (p[0] - f.left - s.at.x) / (innerWidth * 0.45), dy = (p[1] - f.top - s.at.y) / (innerHeight * 0.55), m = Math.hypot(dx, dy); if (m > 1) { dx /= m; dy /= m } to = [dx, dy * 0.6] }
      var kf = calm ? 0 : 1 - Math.exp(-dt / 0.16)
      s.lx += (to[0] - s.lx) * kf; s.ly += (to[1] - s.ly) * kf
      if (!calm && t > blinkAt) { blink(90); blinkAt = t + 2.6 + Math.random() * 3.6 }
      age += dt
      if (age < 5) { s.lid = waking(age); s.draw = 1.3 * (0.35 * Math.min(1, age / 2.7) + 0.65 * smooth(0.1, 2.7, age)); s.fill = smooth(1.7, 3.7, age) }
      else { s.draw = 1.3; s.fill = 1; s.lid += (lidTo - s.lid) * (1 - Math.exp(-dt / (lidTo ? 0.034 : 0.055))); if (s.lid < 0.01) s.lid = 0 }
      s.wake = age < 9 ? smooth(4.2, 4.7, age) * (1 - smooth(4.9, 7.5, age)) : 0
      if (age > 1.9) root.classList.add('woke')
      if (age > 6 && root.classList.contains('ch-intro')) root.classList.remove('ch-intro')
      for (var i = 0; i < 3; i++) { s.sky[i] += (tint[i] - s.sky[i]) * (1 - Math.exp(-dt / 0.4)); var L = TONE[look.time][i] * (view === 'models' ? 0.86 + 0.16 * tint[i] : 1); s.light[i] += (L - s.light[i]) * (1 - Math.exp(-dt / 0.5)) }
      gild(at, dt, f); face.draw(s)
      if (!face.slow || busy && age < 7 || (turn = !turn)) drawDust()      // 背景的流光慢，隔一格画
      if (view === 'models') M.forEach(function (m) {
        var d = Math.min(window.devicePixelRatio || 1, 2), w = Math.round(m.cv.clientWidth * d), h = Math.round(m.cv.clientHeight * d)
        if (!w || !h) return
        if (m.cv.width !== w || m.cv.height !== h) { m.cv.width = w; m.cv.height = h }
        if (m === hot) m.k = Math.min(1, m.k + dt / 1.9); else m.k = Math.min(1, m.k + dt / 1.2)
        var g = m.cv.getContext('2d'); g.clearRect(0, 0, w, h); ClaudeModels.draw(m.id, g, w, h, m.k, t + 5, m.tint)
      })
    }
    document.body.appendChild(root)
    choose(M.filter(function (m) { return m.id === picked })[0]); show('home')
    current = { close: close, show: show, light: function (id) { light(M.filter(function (m) { return m.id === id })[0]) }, state: s, ready: face.ready }
    face.ready.catch(function (e) { console.error('[claude-home]', e) }).then(function () { requestAnimationFrame(function () { root.classList.add('on') }); age = calm ? 99 : 0; if (!calm) root.classList.add('ch-intro'); if (!o.quiet) input.focus({ preventScroll: true }) })
    raf = requestAnimationFrame(frame)
    return current
  }
  window.ClaudeHome = { open: open, current: function () { return current } }
})()
