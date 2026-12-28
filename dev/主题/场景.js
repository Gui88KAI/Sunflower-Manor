// 半边脸的矢量 + 图案 → 插件用的 scene.ts。node dev/主题/场景.js
const fs = require('fs'), path = require('path'), F = JSON.parse(fs.readFileSync(path.join(__dirname, 'face.json'), 'utf8')), P = JSON.parse(fs.readFileSync(path.join(__dirname, '图案.json'), 'utf8'))
function pen() { let s = '', x = 0, y = 0, last = ''; const r = Math.round, add = (c, ...v) => { let t = ''; for (const a of v) { const n = String(r(a)); t += t === '' || n[0] === '-' ? n : ' ' + n } s += c === last && c !== 'm' && c !== 'M' ? (t[0] === '-' ? '' : ' ') + t : c + t; last = c }; return { M(a, b) { a = r(a); b = r(b); add(s ? 'm' : 'M', s ? a - x : a, s ? b - y : b); x = a; y = b }, L(a, b) { a = r(a); b = r(b); if (a === x && b === y) return; add('l', a - x, b - y); x = a; y = b }, Q(c, d, a, b) { c = r(c); d = r(d); a = r(a); b = r(b); if (a === x && b === y) return; add('q', c - x, d - y, a - x, b - y); x = a; y = b }, get s() { return s } } }
const draw = L => { const Z = pen(); for (const l of L) { const p = l.p; Z.M(...p[0]); if (p.length < 3) { for (const q of p.slice(1)) Z.L(...q); continue } for (let i = 1; i < p.length - 1; i++) { const e = i === p.length - 2 ? p[i + 1] : [(p[i][0] + p[i + 1][0]) / 2, (p[i][1] + p[i + 1][1]) / 2]; Z.Q(...p[i], ...e) } } return Z.s }
const G = a => a.map(f => `<path fill="${f.c}" stroke="${f.c}" d="${f.d}"/>`).join(''), N = 9, L = F.lines.filter(l => !l.lash), lines = Array.from({ length: N }, (_, i) => draw(L.slice(Math.floor(i * L.length / N), Math.floor((i + 1) * L.length / N))))
/** 从一条路径里取出某一块，写成绝对坐标 */
const part = (d, ok) => {
  const T = d.match(/[MmLlQqzZ]|-?\d+\.?\d*/g), out = []; let i = 0, c = '', x = 0, y = 0, sx = 0, sy = 0, cur
  while (i < T.length) {
    if (/[A-Za-z]/.test(T[i])) { c = T[i++]; if (/z/i.test(c)) { x = sx; y = sy; continue } }
    const n = /q/i.test(c) ? 4 : 2, v = T.slice(i, i += n).map((t, k) => +t + (c > 'Z' ? (k % 2 ? y : x) : 0)); x = v[n - 2]; y = v[n - 1]
    if (/m/i.test(c)) { out.push(cur = { s: 'M' + v.join(' '), p: [] }); sx = x; sy = y; c = c === 'm' ? 'l' : 'L' } else cur.s += c.toUpperCase() + v.join(' ')
    cur.p.push(...v)
  }
  const box = p => { const X = p.filter((_, k) => k % 2 === 0), Y = p.filter((_, k) => k % 2); return [Math.min(...X), Math.max(...X), Math.min(...Y), Math.max(...Y)] }
  const hit = out.filter(o => ok(box(o.p))); if (hit.length !== 1) throw new Error('找到 ' + hit.length + ' 块'); return hit[0].s + 'z'
}
// 描得太重的两处盖淡些：鼻翼下面那块影子、嘴角那个点
const soft = [[6, '#ab836c', .8, b => b[1] < 16 && b[2] > 560 && b[3] < 595], [5, '#8d5d4b', .62, b => b[0] > 80 && b[1] < 110 && b[2] > 660 && b[3] < 680]].map(([i, c, o, ok]) => `<path fill="${c}" stroke="${c}" opacity="${o}" d="${part(F.body[i].d, ok)}"/>`).join('')
const S = {
  // 渐变和裁剪。p 只有眼睛周围留着光，其余沉进夜里；r 往右淡进底色；t 右边对话那块再压暗一点，字才清楚
  DEFS: `<filter id="s" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="13"/></filter><clipPath id="c"><path d="M-2-40L175-40L345 300L345 560L318 640L228 742L70 834L-2 834z"/></clipPath><clipPath id="e"><path d="M124 402Q136 372 165 356Q205 338 250 352Q290 366 306 392Q292 424 264 440Q210 457 156 440Q132 430 124 402z"/></clipPath><radialGradient id="i"><stop offset="0" stop-color="#ffe59a"/><stop offset="1" stop-color="#ffb63e" stop-opacity="0"/></radialGradient><radialGradient id="p" gradientUnits="userSpaceOnUse" cx="205" cy="392" r="660"><stop offset="0" stop-color="#090a14" stop-opacity="0"/><stop offset=".34" stop-color="#090a14" stop-opacity=".06"/><stop offset=".74" stop-color="#090a14" stop-opacity=".5"/><stop offset="1" stop-color="#0b0c15" stop-opacity=".88"/></radialGradient><linearGradient id="r" gradientUnits="userSpaceOnUse" x1="400" y1="0" x2="668" y2="0"><stop offset="0" stop-color="#0b0c15" stop-opacity="0"/><stop offset="1" stop-color="#0b0c15"/></linearGradient><linearGradient id="t" gradientUnits="userSpaceOnUse" x1="270" y1="0" x2="470" y2="0"><stop offset="0" stop-color="#0b0c15" stop-opacity="0"/><stop offset="1" stop-color="#0b0c15" stop-opacity=".34"/></linearGradient><linearGradient id="n" x2="0" y2="1">${Array.from({ length: 10 }, (_, i) => { const k = i / 9; return `<stop offset="${+(.1915 + .8085 * k).toFixed(3)}" stop-color="#10101a" stop-opacity="${+(1 - k * k * (3 - 2 * k)).toFixed(3)}"/>` }).join('')}</linearGradient><linearGradient id="g" x2="0" y2="1"><stop offset="0" stop-color="#12142a"/><stop offset="1" stop-color="#0b0c15"/></linearGradient>`,
  PAINT: `<g><path fill="#0d0a10" d="M412 276L450 262L590 256L604 300L586 372L608 464L560 520L500 516L438 508L446 392L408 330z"/><g clip-path="url(#c)"><path fill="#b39178" d="M-60-60H600V960H-60z"/><g filter="url(#s)">${G(F.skin)}</g></g><g stroke-linejoin="round"><g stroke-width="7">${G(F.base)}</g><g stroke-width="2">${G(F.body)}</g></g><g stroke-width="3">${soft}</g></g>`,
  GEMS: G(F.gems),
  WHITE: '<path fill="#b4aaa8" d="M130 402Q140 378 165 366Q205 350 250 362Q285 374 300 392Q285 420 262 434Q205 446 158 434Q136 424 130 402z"/><path fill="#83737a" opacity=".62" d="M136 390Q165 364 205 356Q258 358 297 390Q250 376 205 377Q165 378 136 390z"/>' + G(F.white),
  IRIS: G(F.iris),
  LASH: '<path fill="#1d0b08" d="M146 378Q165 358 205 349Q258 352 304 390Q258 370 205 363Q168 366 146 378z"/>' + G(F.lash),
  HALF: G(F.half), SHUT: G(F.shut), CLOSED: draw(F.lines.filter(l => l.lash)),
}
const dust = Array.from({ length: 9 }, (_, i) => { const n = 60 + (i * 53) % 110; return [(i * 21.7 + 6) % 96, 5 + (i * 23.3) % 88, n, Math.round(n / 10), +(1 + i % 3 * .5).toFixed(1)] })
const live = `.in .ln path{stroke-dasharray:1 1;animation:dr 2.5s cubic-bezier(.35,.05,.4,1) var(--t) both}.in .ln{animation:ik 2.1s ease 2.5s both}.in .la{animation:la 4.9s ease both}.in .pt{animation:pt 2.3s ease 2.1s both}.in .op{animation:pt .3s ease 4.7s both}.s1,.sh{opacity:0}.in .s1{animation:s1 4.9s linear both}@keyframes dr{from{stroke-dashoffset:1}to{stroke-dashoffset:0}}@keyframes ik{from{stroke:#ffd27a;opacity:1}}@keyframes pt{from{opacity:0}}@keyframes la{0%,30%{opacity:0}42%,92%{opacity:1}100%{opacity:0}}@keyframes s1{0%,44%{opacity:0}74%,95%{opacity:1}100%{opacity:0}}.sh{animation:bl 11s step-end 8s infinite}.oe{animation:bo 11s step-end 8s infinite}@keyframes bl{0%{opacity:0}96%{opacity:1}97.7%{opacity:0}}@keyframes bo{0%{opacity:1}96%{opacity:0}97.7%{opacity:1}}.in .du{animation:du 30s ease-out both}@keyframes du{from{transform:translate(-560px,56px)}}.on path{animation:l var(--m) cubic-bezier(.4,.1,.3,1) var(--t) both}@keyframes l{0%{stroke-dashoffset:1;opacity:0}3%{opacity:1}100%{stroke-dashoffset:0}}`
const card = id => ({ d: P.art[id].d, s: P.art[id].s, css: P.css + P.art[id].css })
// 图案各自占的地方 [左, 上, 宽, 高]，做小图标时裁紧
const BOX = Object.fromEntries(Object.entries({ haiku: [50, 81, 237, 207], sonnet: [52, 79, 240, 216], opus: [3, 33, 330, 274], fable: [30, 27, 273, 273] }).map(([k, [x, y, w, h]]) => { const m = Math.max(w, h) + 22; return [k, [Math.round(x + w / 2 - m / 2), Math.round(y + h / 2 - m / 2), m]] }))
const threads = (() => { const W = 420, H = 28, L = [[7, 120, 13, 1.1, 0, .7], [20, 86, 17, .8, 5, .5], [13, 150, 21, 1.3, 9, .6], [4, 64, 15, .7, 11, .45], [24, 104, 19, 1, 15, .55]]; return '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ' + W + ' ' + H + '" width="' + W + '" height="' + H + '"><style>path{transform:translateX(-170px);animation:f var(--s) linear var(--d) infinite}@keyframes f{to{transform:translateX(' + (W + 10) + 'px)}}</style><defs><linearGradient id="t"><stop offset="0" stop-color="#ffc468" stop-opacity="0"/><stop offset="1" stop-color="#ffe2a6"/></linearGradient><linearGradient id="q"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".35" stop-color="#fff"/><stop offset=".8" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient><mask id="k"><rect width="' + W + '" height="' + H + '" fill="url(#q)"/></mask></defs><g mask="url(#k)"><g fill="none" stroke="url(#t)" stroke-linecap="round">' + L.map(([y, n, s, w, d, o]) => '<path style="--s:' + s + 's;--d:-' + d + 's" stroke-width="' + w + '" opacity="' + o + '" d="M0 ' + y + 'L' + n + ' ' + (y - n * .045).toFixed(1) + '"/>').join('') + '</g></g></svg>' })()
const ts = `// 由 dev/主题/场景.js 生成，别手改。半边脸是照原画描成的矢量，图案是从选模型那页取的
${Object.entries(S).map(([k, v]) => `const ${k} = ${JSON.stringify(v)}`).join('\n')}
const LINES: readonly string[] = ${JSON.stringify(lines)}
const DUST: readonly (readonly number[])[] = ${JSON.stringify(dust)}
const LIVE = ${JSON.stringify(live)}
type Stroke = readonly [number, number, string, number, string]
const MARK: Record<string, readonly Stroke[]> = ${JSON.stringify(P.lite)}
const CARD: Record<string, { d: string; s: string; css: string }> = ${JSON.stringify(Object.fromEntries(Object.keys(P.art).map(k => [k, card(k)])))}
const BOX: Record<string, readonly [number, number, number]> = ${JSON.stringify(BOX)}
export type Model = { id: string; name: string; cn: string; line: string; note: string }
export const MODELS: readonly Model[] = ${JSON.stringify(P.list.map(({ id, name, cn, line, note }) => ({ id, name, cn, line, note })))}
/** 这一格的样子。draw 线勾到哪（0–1）；paint 颜色透出来多少；lid 0 睁着 1 半睁 2 闭上；look 瞳孔挪多少；glow 眼里和花上的光；run 发丝上那道光走到第几组（-1 没有）；mark 图案画到第几秒；gain 画本身多亮 */
export type Pose = { draw: number; paint: number; lid: 0 | 1 | 2; look: readonly [number, number]; glow: number; run: number; mark: number; gain: number }
export const REST: Pose = { draw: 1, paint: 1, lid: 0, look: [0, 0], glow: 0.5, run: -1, mark: 99, gain: 1 }
const on = (v: number): number => (v < 0 ? 0 : v > 1 ? 1 : v)
const n2 = (v: number): string => String(Math.round(v * 100) / 100)
const tint = (k: number): string => '#' + [[255, 67], [210, 22], [122, 12]].map(([a = 0, b = 0]) => Math.round(a + (b - a) * k).toString(16).padStart(2, '0')).join('')
const mark = (model: string | undefined, at: number, isLive: boolean, isFresh: boolean): string => {
  const list = model === undefined ? undefined : MARK[model]
  if (list === undefined || at <= 0) return ''
  const shown = isLive ? 0.24 : at < 6 ? 0.85 : 0.24

  return '<svg x="64%" y="8%" width="330" height="360" viewBox="0 0 336 366"><g fill="none" stroke-linecap="round" stroke-linejoin="round" opacity="' + n2(shown) + '"' + (isLive && isFresh ? ' class="on"' : '') + '>' + list.map(([t, m, c, w, d]) => {
    const k = isLive ? 1 : m === 0 ? (at >= t ? 1 : 0) : on((at - t) / m)

    return k <= 0 ? '' : '<path pathLength="1" stroke="' + c + '" stroke-width="' + w + '"' + (m === 0 ? '' : ' stroke-dasharray="1 1.1"') + (k < 1 ? ' stroke-dashoffset="' + n2(1 - k) + '"' : '') + (isLive && isFresh ? ' style="--t:' + t + 's;--m:' + (m || 0.4) + 's"' : '') + ' d="' + d + '"/>'
  }).join('') + '</g></svg>'
}
/** 脸的正中就是窗口左边那条边。平时按窗口的高放大；窗口矮于 1120 时不再缩小（.f，以眼睛的高度为准放大回来），眼睛才不会缩到侧栏底下去。
    最上面（.n）慢慢沉进暗里：往上翻的时候，应用会在顶上垫一条实心的暗条放你问的那句话，画要是亮着，就看得出一道黑边 */
const wrap = (css: string, face: string, rest: string, isIntro: boolean): string => '<svg xmlns="http://www.w3.org/2000/svg" width="100%" height="100%"><style>.f{transform-origin:0 48.6%;transform:scale(max(1,1120px / 100vh))}' + css + '</style><defs>' + DEFS + '</defs><g' + (isIntro ? ' class="in"' : '') + '><rect width="100%" height="100%" fill="url(#g)"/><g class="f"><svg y="-16.7%" width="200%" height="135%" viewBox="0 0 648 864" preserveAspectRatio="xMinYMid meet" overflow="visible">' + face + '<path fill="url(#p)" d="M-400-200H900V1100H-400z"/><path fill="url(#r)" d="M400-200H669V1100H400z"/><path fill="#0b0c15" d="M668-200H6000V1100H668z"/></svg></g>' + DUST.map(([x = 0, y = 0, n = 0, v = 0, w = 1]) => '<svg x="' + x + '%" y="' + y + '%" overflow="visible"><path class="du" fill="none" stroke="#ffd99a" stroke-linecap="round" stroke-width="' + w + '" opacity=".24" d="M0 0l' + n + '-' + v + '"/></svg>').join('') + '<rect width="100%" height="100%" fill="url(#t)"/><rect class="n" width="100%" height="37.6%" fill="url(#n)"/>' + rest + '</g></svg>'
const lit = new Map<number, Record<'paint' | 'gems' | 'white' | 'iris' | 'lash' | 'half' | 'shut', string>>()
/** 把画里的颜色整体调亮，每档只算一次 */
const art = (gain: number) => {
  const kept = lit.get(gain)
  if (kept !== undefined) return kept
  const up = (s: string): string => (gain === 1 ? s : s.replace(/"#([0-9a-f]{6})"/g, (_, x: string) => '"#' + [0, 2, 4].map(i => Math.min(255, Math.round(parseInt(x.slice(i, i + 2), 16) * gain)).toString(16).padStart(2, '0')).join('') + '"'))
  const made = { paint: up(PAINT), gems: up(GEMS), white: up(WHITE), iris: up(IRIS), lash: up(LASH), half: up(HALF), shut: up(SHUT) }
  lit.set(gain, made)

  return made
}
const lights = (glow: number): string => '<circle cx="503" cy="250" r="130" fill="url(#i)" opacity="' + n2(glow * 0.75) + '"/>'
/** 一格静止的画。没有显卡的机器上，应用会把背景定住，就由插件一格格递过去 */
export const still = (model: string | undefined, p: Pose): string => {
  const a = art(p.gain)
  const eye = p.lid === 2 ? a.shut : p.lid === 1 ? a.half : a.white + '<g clip-path="url(#e)"><g transform="translate(' + n2(p.look[0]) + ' ' + n2(p.look[1]) + ')">' + a.iris + '<ellipse cx="205" cy="418" rx="42" ry="26" fill="url(#i)" opacity="' + n2(p.glow) + '"/></g></g>' + a.lash
  const color = p.paint <= 0 ? '' : '<g' + (p.paint < 1 ? ' opacity="' + n2(p.paint) + '"' : '') + '>' + a.paint + lights(p.glow) + '<g stroke-width=".8">' + a.gems + eye + '</g></g>'
  const ink = LINES.map((d, i) => {
    const k = on(p.draw * 1.5 - (i * 0.5) / LINES.length)

    return k <= 0 ? '' : '<path' + (k < 1 ? ' pathLength="1" stroke-dasharray="1 1.1" stroke-dashoffset="' + n2(1 - k) + '"' : '') + ' d="' + d + '"/>'
  }).join('')
  const run = p.run < 0 ? '' : '<g stroke="#ffd98a" stroke-width="1.8">' + LINES.map((d, i) => { const k = 1 - Math.abs(i - p.run) / 1.6; return k <= 0 ? '' : '<path opacity="' + n2(k * 0.8) + '" d="' + d + '"/>' }).join('') + '</g>'
  const closed = p.paint < 1 && p.draw > 0.35 ? '<path stroke="' + tint(p.paint) + '" opacity="' + n2(on((p.draw - 0.35) * 2)) + '" d="' + CLOSED + '"/>' : ''

  return wrap('', color + '<g fill="none" stroke-width="' + n2(1.7 - p.paint * 0.4) + '" stroke-linecap="round" stroke-linejoin="round"><g stroke="' + tint(p.paint) + '" opacity="' + n2(1 - p.paint * 0.18) + '">' + ink + '</g>' + closed + run + '</g>', mark(model, p.mark, false, false), false)
}
/** 有显卡的机器：动画写在画里，应用自己流畅地放。isIntro 先勾线、再上色、再睁眼；isFresh 刚换了模型 */
export const live = (model: string | undefined, isIntro: boolean, isFresh: boolean, gain = 1): string => wrap(LIVE, '<g class="pt">' + art(gain).paint + lights(0.5) + '<g stroke-width=".8">' + GEMS + '</g></g><g class="oe"><g class="op" stroke-width=".8">' + WHITE + IRIS + '<ellipse cx="205" cy="418" rx="42" ry="26" fill="url(#i)" opacity=".5"/>' + LASH + '</g></g><g class="sh" stroke-width=".8">' + SHUT + '</g><g class="s1" stroke-width=".8">' + SHUT + '</g><g class="ln" fill="none" stroke="#43160c" stroke-width="1.3" stroke-linecap="round" stroke-linejoin="round" opacity=".82">' + LINES.map((d, i) => '<path pathLength="1" style="--t:' + n2(i * 0.11) + 's" d="' + d + '"/>').join('') + '</g><path class="la" fill="none" stroke="#ffd27a" stroke-width="1.7" stroke-linecap="round" opacity="0" d="' + CLOSED + '"/>', mark(model, 99, true, isFresh), isIntro)
/** 整张脸由启动器留在后面的那一份画（应用不收图片，原画只能由它来）：这里只铺一片底色，右边留着模型的图案 */
export const ground = (model: string | undefined, at: number, isLive: boolean, isFresh: boolean): string => '<svg xmlns="http://www.w3.org/2000/svg" width="100%" height="100%">' + (isLive ? '<style>.on path{animation:l var(--m) cubic-bezier(.4,.1,.3,1) var(--t) both}@keyframes l{0%{stroke-dashoffset:1;opacity:0}3%{opacity:1}100%{stroke-dashoffset:0}}</style>' : '') + '<rect width="100%" height="100%" fill="#0b0c15"/>' + mark(model, at, isLive, isFresh) + '</svg>'
/** 一幅图案。isLive：一笔笔画出来；isDim：暗着；turn 换个数就从头画一遍 */
export const card = (model: string, isLive: boolean, isDim: boolean, turn = 0): string => { const c = CARD[model]; return c === undefined ? '' : '<svg xmlns="http://www.w3.org/2000/svg" id="n' + turn + '" viewBox="0 0 336 366" width="336" height="366"' + (isLive ? ' class="on"' : '') + '><style>' + c.css + '</style><defs>' + c.d + '</defs><g' + (isDim ? ' opacity=".42"' : '') + '>' + c.s + '</g></svg>' }
const SERIF = "font-family:'Noto Serif SC','Source Han Serif SC',Georgia,'Songti SC',serif"
const SANS = "font-family:'Microsoft YaHei UI','PingFang SC',sans-serif"
export type Column = { width: number; height: number; name: string; cn: string; version: string; line: string; tag: string }
/** 选模型的一栏，和开屏里那页同一套。rest 平时：只有淡淡的线稿；lit 指到了：图案放大、从头画一遍，底下多一句话；on 正在用的：一直亮着 */
export const column = (model: string, state: 'rest' | 'lit' | 'on', c: Column, turn = 0): string => {
  const a = CARD[model]
  if (a === undefined) return ''
  const isLit = state !== 'rest'
  const top = c.height - 62
  const k = (isLit ? top + 8 : top - 22) / 366
  const x = 16
  const drawn = isLit ? a.s : '<g fill="none" stroke-linecap="round" stroke-linejoin="round">' + (MARK[model] ?? []).map(([, , color, v, d]) => '<path stroke="' + color + '"' + (v > 20 ? ' stroke-opacity=".5"' : '') + ' stroke-width="' + n2(v > 20 ? v : v * 1.25) + '" d="' + d + '"/>').join('') + '</g>'
  const tag = c.tag === '' ? '' : '<g transform="translate(' + (x + c.cn.length * 14 + 10) + ' ' + (top + 32) + ')"><rect y="-14" width="' + (c.tag.length * 12 + 14) + '" height="19" rx="5" fill="#e28e42" fill-opacity=".2"/><text x="7" style="' + SANS + '" font-size="12" fill="#ffc27a">' + c.tag + '</text></g>'

  return '<svg xmlns="http://www.w3.org/2000/svg" id="n' + turn + '" width="' + c.width + '" height="' + c.height + '" viewBox="0 0 ' + c.width + ' ' + c.height + '"' + (isLit ? ' class="on"' : '') + '><style>' + (isLit ? a.css : '') + '.say{animation:say .5s ease .25s both}@keyframes say{from{opacity:0;transform:translateY(4px)}}</style><defs>' + (isLit ? a.d : '') + '<linearGradient id="col" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#f3c069" stop-opacity=".17"/><stop offset=".6" stop-color="#f3c069" stop-opacity="0"/></linearGradient></defs>'
    + (state === 'lit' ? '<rect width="100%" height="100%" fill="#15131c"/>' : '') + (isLit ? '<rect width="100%" height="100%" fill="url(#col)"/>' : '')
    + '<path d="M.5 6V' + (c.height - 6) + '" stroke="#f3c069" stroke-opacity=".3"/>'
    + '<g transform="translate(' + n2(c.width / 2 - 168 * k) + ' ' + n2(isLit ? -4 : 11) + ') scale(' + (Math.round(k * 1000) / 1000) + ')"' + (isLit ? '' : ' opacity=".62"') + '>' + drawn + '</g>'
    + '<text x="' + x + '" y="' + (top + 12) + '" style="' + SERIF + '" font-size="23" font-weight="500" fill="#fff" fill-opacity="' + (isLit ? 1 : 0.86) + '">' + c.name + '<tspan dx="7" font-size="13" fill-opacity=".72">' + c.version + '</tspan></text>'
    + '<text x="' + x + '" y="' + (top + 32) + '" style="' + SERIF + '" font-size="14" fill="#f3c069">' + c.cn + '</text>' + tag
    + (isLit ? '<text class="say" x="' + x + '" y="' + (top + 53) + '" style="' + SANS + '" font-size="12.5" fill="#f6eadb" fill-opacity=".88">' + c.line + '</text>' : '') + '</svg>'
}
/** 思考强度：一朵太阳花，想得越用力开得越大。level 从 0 到 4；isOn 正在用的那一档，会转着打开 */
export const bloom = (level: number, isOn: boolean, turn = 0): string => {
  const n = [6, 8, 10, 13, 16][level] ?? 8
  const long = [9, 12.5, 16, 19.5, 23][level] ?? 12
  const petal = (r: number, l: number, w: number): string => 'M0 ' + -r + 'C' + n2(w) + ' ' + n2(-r - l * 0.35) + ' ' + n2(w * 0.8) + ' ' + n2(-r - l * 0.75) + ' 0 ' + n2(-r - l) + 'C' + n2(-w * 0.8) + ' ' + n2(-r - l * 0.75) + ' ' + n2(-w) + ' ' + n2(-r - l * 0.35) + ' 0 ' + -r + 'Z'
  const ring = (count: number, l: number, w: number, off: number, fill: string): string => Array.from({ length: count }, (_, i) => '<path transform="rotate(' + n2((360 / count) * i + off) + ')"' + (isOn ? ' fill="' + fill + '" stroke="#5a2c0a"' : ' fill="#e0a848" fill-opacity=".12" stroke="#e0a848"') + ' stroke-width=".9" stroke-linejoin="round" d="' + petal(7, l, w) + '"/>').join('')
  const seeds = Array.from({ length: 13 }, (_, i) => { const r = 1.7 * Math.sqrt(i); const a = i * 2.4; return '<circle cx="' + n2(Math.cos(a) * r) + '" cy="' + n2(Math.sin(a) * r) + '" r=".75"/>' }).join('')

  return '<svg xmlns="http://www.w3.org/2000/svg" id="n' + turn + '" viewBox="-34 -34 68 68" width="68" height="68"><style>.o{animation:o 1.1s cubic-bezier(.2,.8,.3,1.1) both}.r{animation:r 46s linear 1.1s infinite}.g{animation:g 3.6s ease-in-out infinite alternate}@keyframes o{from{transform:rotate(-140deg) scale(.15);opacity:0}}@keyframes r{to{transform:rotate(360deg)}}@keyframes g{from{opacity:.35}to{opacity:.8}}</style><defs><radialGradient id="p" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="31"><stop offset=".22" stop-color="#7a3d0e"/><stop offset=".55" stop-color="#d98f2c"/><stop offset="1" stop-color="#ffd886"/></radialGradient><radialGradient id="h"><stop offset="0" stop-color="#ffcf73" stop-opacity=".75"/><stop offset="1" stop-color="#ffcf73" stop-opacity="0"/></radialGradient></defs>'
    + (isOn ? '<circle class="g" r="' + (long + 11) + '" fill="url(#h)"/>' : '') + '<g' + (isOn ? ' class="o"' : ' opacity=".8"') + '><g' + (isOn ? ' class="r"' : '') + '>'
    + (level > 2 ? ring(n, long * 0.82, long * 0.2, 180 / n, '#a35c18') : '') + ring(n, long, long * 0.24 + 0.6, 0, 'url(#p)') + '</g><circle r="7.6" fill="#2c1509" stroke="#e0a848" stroke-width=".9"/><g fill="#e8b45a">' + seeds + '</g></g></svg>'
}
/** 透明的一块，垫在按钮里撑出大小 */
export const blank = (width: number, height: number): string => '<svg xmlns="http://www.w3.org/2000/svg" width="' + width + '" height="' + height + '" viewBox="0 0 ' + width + ' ' + height + '"></svg>'
/** 几道金色的流光，慢慢飘过去，和开屏、背景里的是一家 */
export const THREADS = ${JSON.stringify(threads)}
/** 一行字那么高的小图标：线加粗，缩小了也认得出。先一笔笔画出来，之后隔几秒有一道光顺着线走一遍；地方小，几乎不占处理器 */
export const icon = (model: string, turn: number): string => {
  const list = MARK[model]
  const box = BOX[model]
  if (list === undefined || box === undefined) return ''

  const w = (v: number): number => Math.max(11, v)
  const lines = list.map(([t, m, c, v, d]) => '<path pathLength="1" stroke="' + c + '" stroke-width="' + w(v) + '"' + (m === 0 ? '' : ' stroke-dasharray="1 1.1"') + ' style="--t:' + t + 's;--m:' + (m || 0.4) + 's" d="' + d + '"/>').join('')
  const light = list.map(([t, m, , v, d]) => (m === 0 ? '' : '<path pathLength="1" stroke-width="' + w(v) + '" style="--t:' + n2(t + 3) + 's" d="' + d + '"/>')).join('')

  return '<svg xmlns="http://www.w3.org/2000/svg" id="n' + turn + '" viewBox="' + box[0] + ' ' + box[1] + ' ' + box[2] + ' ' + box[2] + '" width="34" height="34"><style>.on path{animation:l var(--m) cubic-bezier(.4,.1,.3,1) var(--t) both}@keyframes l{0%{stroke-dashoffset:1;opacity:0}3%{opacity:1}100%{stroke-dashoffset:0}}.li path{stroke-dasharray:.2 1.4;stroke-dashoffset:.25;animation:r 7s linear var(--t) infinite}@keyframes r{0%{stroke-dashoffset:.25}26%,100%{stroke-dashoffset:-1.1}}</style><g fill="none" stroke-linecap="round" stroke-linejoin="round"><g class="on">' + lines + '</g><g class="li" stroke="#fff6dc">' + light + '</g></g></svg>'
}
`
fs.writeFileSync(process.argv[2] || path.join(process.env.USERPROFILE, '.claude/my-plugins/sunflower-startup/hooks/scene.ts'), ts)
const sum = o => Object.values(o).join('').length; console.log('公用', sum(S), '线', lines.join('').length, '图案', Object.keys(P.lite).map(k => k + ' ' + JSON.stringify(P.lite[k]).length).join(', '))
