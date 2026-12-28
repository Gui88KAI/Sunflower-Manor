/* 选模型的四幅线画：Haiku 俳句、Sonnet 十四行诗、Opus 作品、Fable 寓言。
   全部现画，没有图片：draw(名字, 画布上下文, 宽, 高, 画到几成 0–1, 时间秒, 颜色)。 */
(function () {
  'use strict'
  var TAU = Math.PI * 2
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v }
  function smooth(a, b, v) { var k = clamp((v - a) / (b - a), 0, 1); return k * k * (3 - 2 * k) }
  function mix(a, b, k) { return a.map(function (v, i) { return v + (b[i] - v) * k }) }
  function css(c, a) { return 'rgba(' + c.map(function (v) { return Math.round(clamp(v, 0, 1) * 255) }).join(',') + ',' + (a == null ? 1 : a) + ')' }
  var GOLD = [0.98, 0.77, 0.40], PALE = [1, 0.95, 0.80]

  /** 过这些点的一条圆滑曲线，拆成密的折线，好按长度一点点画 */
  function curve(pts, closed) {
    var out = [], n = pts.length, m = closed ? n : n - 1
    function P(i) { return closed ? pts[(i + n) % n] : pts[clamp(i, 0, n - 1)] }
    for (var i = 0; i < m; i++) for (var j = 0; j < 12; j++) {
      var a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2), t = j / 12, t2 = t * t, t3 = t2 * t
      out.push([0, 1].map(function (k) { return 0.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t2 + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t3) }))
    }
    out.push(P(m))
    return out
  }
  function lengths(p) { var l = [0]; for (var i = 1; i < p.length; i++) l.push(l[i - 1] + Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1])); return l }
  /** 画一条线的前 k 成；笔尖有一点亮光。wide 是最粗处，两头收细 */
  function stroke(g, p, k, wide, color, alpha, plain) {
    if (k <= 0) return null
    var l = p.len || (p.len = lengths(p)), all = l[l.length - 1], end = all * Math.min(1, k), tip = p[0]
    g.strokeStyle = color; g.lineCap = 'round'; g.lineJoin = 'round'
    if (plain) {
      g.globalAlpha = alpha; g.lineWidth = wide; g.beginPath(); g.moveTo(p[0][0], p[0][1])
      for (var i = 1; i < p.length && l[i] <= end; i++) { g.lineTo(p[i][0], p[i][1]); tip = p[i] }
      g.stroke()
    } else {
      /* 当成一条中间粗、两头细的带子，一次填满，半透明时也不会有叠印 */
      var L = [], R = []
      for (var a = 0; a < p.length && l[a] <= end; a++) {
        var q = p[Math.max(0, a - 1)], n = p[Math.min(p.length - 1, a + 1)], dx = n[0] - q[0], dy = n[1] - q[1], m = Math.hypot(dx, dy) || 1, h = wide * 0.5 * (0.22 + 0.78 * Math.pow(Math.sin(Math.PI * clamp(l[a] / all, 0.01, 0.99)), 0.7))
        L.push([p[a][0] - dy / m * h, p[a][1] + dx / m * h]); R.push([p[a][0] + dy / m * h, p[a][1] - dx / m * h]); tip = p[a]
      }
      if (L.length > 1) { g.globalAlpha = alpha; g.fillStyle = color; g.beginPath(); L.concat(R.reverse()).forEach(function (v, i) { i ? g.lineTo(v[0], v[1]) : g.moveTo(v[0], v[1]) }); g.closePath(); g.fill() }
    }
    if (k < 1) glow(g, tip[0], tip[1], wide * 5, PALE, alpha)
    return tip
  }
  function glow(g, x, y, r, c, a) {
    if (a <= 0.005) return
    var f = g.createRadialGradient(x, y, 0, x, y, r)
    f.addColorStop(0, css(c, 0.95)); f.addColorStop(0.25, css(c, 0.42)); f.addColorStop(1, css(c, 0))
    g.globalAlpha = a; g.fillStyle = f; g.fillRect(x - r, y - r, r * 2, r * 2)
  }

  /* ── Haiku 俳句：五、七、五，一共十七个音。三行水纹上十七颗露珠，一片叶子落在中间那行 ── */
  function haiku(g, u, k, t, tint) {
    var rows = [[5, -0.30], [7, 0.02], [5, 0.34]], gap = 0.105, n = 0
    rows.forEach(function (row, r) {
      var w = (row[0] - 1) * gap + 0.16, p = []
      for (var i = 0; i <= 40; i++) { var x = -w / 2 + w * i / 40; p.push([x * u, (row[1] + 0.010 * Math.sin(x * 26 + t * 1.1 + r * 1.7) + (r === 1 ? leafDip(x, t) : 0)) * u]) }
      stroke(g, p, smooth(r * 0.2, r * 0.2 + 0.42, k), 0.0075 * u, css(mix(GOLD, tint, 0.55)), 0.9)
      for (var j = 0; j < row[0]; j++, n++) {
        var on = smooth(0.12 + n * 0.042, 0.22 + n * 0.042, k), bx = (j - (row[0] - 1) / 2) * gap, y = row[1] - 0.034 + 0.010 * Math.sin(bx * 26 + t * 1.1 + r * 1.7)
        /* 念到哪个音，哪颗就亮 */
        var said = Math.exp(-Math.pow(((t * 2.2) % 23 - n) / 0.7, 2))
        glow(g, bx * u, y * u, (0.034 + 0.03 * said) * u, mix(PALE, tint, 0.25), on * (0.45 + 0.55 * said))
        g.globalAlpha = on; g.fillStyle = css(PALE); g.beginPath(); g.arc(bx * u, y * u, (0.0075 + 0.003 * said) * u, 0, TAU); g.fill()
      }
    })
    /* 落叶：十秒一片，落在第二行，荡出一圈 */
    var c = (t % 10) / 10, fall = smooth(0, 0.55, c), x0 = 0.18 * Math.cos(c * 9) * (1 - fall) + 0.06, y0 = -0.62 + 0.62 * fall, a = smooth(0.2, 0.5, k) * smooth(0, 0.06, c) * (1 - smooth(0.86, 1, c))
    var ring = clamp((c - 0.53) / 0.4, 0, 1)
    if (ring > 0 && ring < 1) for (var q = 0; q < 2; q++) { var rr = clamp(ring - q * 0.16, 0, 1) * 0.34; g.globalAlpha = a * (1 - ring) * 0.8; g.strokeStyle = css(PALE); g.lineWidth = 0.004 * u; g.beginPath(); g.ellipse(x0 * u, 0.02 * u, rr * u, rr * 0.16 * u, 0, 0, TAU); g.stroke() }
    g.save(); g.translate(x0 * u, (y0 - 0.012) * u); g.rotate((1 - fall) * Math.sin(c * 11) * 0.9 + 0.5); g.scale(1, 0.55 + 0.45 * (1 - fall) * Math.abs(Math.cos(c * 8)))
    g.globalAlpha = a; g.fillStyle = css([0.86, 0.42, 0.20]); g.beginPath(); g.moveTo(-0.055 * u, 0); g.quadraticCurveTo(0, -0.042 * u, 0.062 * u, 0); g.quadraticCurveTo(0, 0.042 * u, -0.055 * u, 0); g.fill()
    g.strokeStyle = css(GOLD); g.lineWidth = 0.004 * u; g.beginPath(); g.moveTo(-0.082 * u, 0.006 * u); g.lineTo(0.05 * u, 0); g.stroke(); g.restore()
  }
  function leafDip(x, t) { var c = (t % 10) / 10; return 0.012 * Math.exp(-Math.pow((x - 0.06) / 0.06, 2)) * smooth(0.5, 0.56, c) * (1 - smooth(0.7, 0.95, c)) }

  /* ── Sonnet 十四行诗：十四道线绕成一朵玫瑰，最后两行（押韵的对句）最亮 ── */
  var ROSE = (function () {
    var lines = []
    for (var i = 0; i < 14; i++) {
      var f = i / 13, R = 0.045 + 0.36 * Math.pow(f, 0.92), a0 = i * 2.399 + 0.4, span = 3.5 - f * 1.35, p = []
      for (var j = 0; j <= 60; j++) {
        var s = j / 60, a = a0 + (s - 0.5) * span, lip = Math.pow(Math.abs(s - 0.5) * 2, 3)      // 花瓣：中间鼓，两头往里收，边上微微翻卷
        var r = R * (1.04 - (0.36 - 0.20 * f) * lip + 0.035 * Math.sin(s * 9 + i) * f)
        p.push([Math.cos(a) * r, Math.sin(a) * r * 0.94 + 0.02 * f])
      }
      lines.push(p)
    }
    return lines
  })()
  function sonnet(g, u, k, t, tint) {
    var beat = (t * 1.1) % 19
    ROSE.forEach(function (p, i) {
      var last = i > 11, said = Math.exp(-Math.pow((beat - i) / 0.9, 2)), open = 1 + 0.018 * Math.sin(t * 0.7 - i * 0.35)
      var q = p.map(function (v) { return [v[0] * u * open, v[1] * u * open] })
      stroke(g, q, smooth(i * 0.055, i * 0.055 + 0.26, k), (last ? 0.0135 : 0.0105) * u, css(last ? mix(PALE, GOLD, 0.25) : mix(GOLD, tint, 0.62 - i * 0.03)), last ? 1 : 0.72 + 0.28 * said)
      if (said > 0.05 && k >= 1) { var m = q[Math.round(((t * 1.1) % 1) * 60)]; glow(g, m[0], m[1], 0.05 * u, PALE, said * 0.8) }
    })
    glow(g, 0, 0, 0.30 * u, mix(GOLD, tint, 0.5), 0.20 * smooth(0.5, 1, k))
  }

  /* ── Opus 作品：五条谱线从下面铺过来，音符顺着走，上面立起一座管风琴 ── */
  function opus(g, u, k, t, tint) {
    var n = 13, base = 0.20, w = 0.062
    for (var i = 0; i < n; i++) {
      var d = Math.abs(i - 6), h = (0.70 - 0.060 * d - (d % 2 ? 0.045 : 0)), x = (i - 6) * w, up = smooth(0.32 + d * 0.05, 0.62 + d * 0.05, k)
      if (up <= 0) continue
      var ring = Math.pow(0.5 + 0.5 * Math.sin(t * 1.5 - d * 0.75), 6), top = base - h * up, r = w * 0.40, f = g.createLinearGradient((x - r) * u, 0, (x + r) * u, 0), c = mix(GOLD, tint, 0.25)
      f.addColorStop(0, css(mix(c, [0.25, 0.10, 0.02], 0.62))); f.addColorStop(0.34, css(mix(c, PALE, 0.35 + 0.45 * ring))); f.addColorStop(0.62, css(c)); f.addColorStop(1, css(mix(c, [0.25, 0.10, 0.02], 0.72)))
      g.globalAlpha = 0.30 + 0.55 * up; g.fillStyle = f
      g.beginPath(); g.moveTo((x - r) * u, base * u); g.lineTo((x - r) * u, top * u); g.ellipse(x * u, top * u, r * u, r * 0.34 * u, 0, Math.PI, 0); g.lineTo((x + r) * u, base * u); g.closePath(); g.fill()
      /* 管口和出音的那道口子 */
      g.globalAlpha = 0.9 * up; g.fillStyle = css([0.10, 0.05, 0.05]); g.beginPath(); g.ellipse(x * u, top * u, r * 0.78 * u, r * 0.22 * u, 0, 0, TAU); g.fill()
      g.beginPath(); g.moveTo((x - r * 0.62) * u, (base - 0.075) * u); g.quadraticCurveTo(x * u, (base - 0.128) * u, (x + r * 0.62) * u, (base - 0.075) * u); g.closePath(); g.fill()
      glow(g, x * u, (top - 0.03) * u, (0.07 + 0.05 * ring) * u, mix(PALE, tint, 0.2), ring * 0.6 * smooth(0.9, 1, k))
    }
    /* 五线谱 */
    function staff(x, l) { return base + 0.055 + l * 0.030 + 0.030 * Math.sin(x * 4.2 + t * 0.6) + 0.05 * x * x }
    for (var l = 0; l < 5; l++) { var p = []; for (var j = 0; j <= 60; j++) { var X = -0.55 + 1.10 * j / 60; p.push([X * u, staff(X, l) * u]) } stroke(g, p, smooth(l * 0.04, 0.42 + l * 0.04, k), 0.0065 * u, css(mix(PALE, GOLD, 0.4)), 0.92) }
    for (var m = 0; m < 6; m++) {
      var nx = ((m / 6 + t * 0.035) % 1) * 1.04 - 0.52, line = [3, 1.5, 0.5, 2, 1, 2.5][m], ny = staff(nx, line), on = smooth(0.4, 0.7, k) * smooth(-0.52, -0.40, nx) * (1 - smooth(0.40, 0.52, nx))
      g.save(); g.globalAlpha = on; g.translate(nx * u, ny * u); g.rotate(-0.35); g.fillStyle = css(PALE); g.beginPath(); g.ellipse(0, 0, 0.0185 * u, 0.0135 * u, 0, 0, TAU); g.fill(); g.restore()
      g.globalAlpha = on; g.strokeStyle = css(PALE); g.lineWidth = 0.0055 * u; g.beginPath(); g.moveTo((nx + 0.016) * u, (ny - 0.004) * u); g.lineTo((nx + 0.016) * u, (ny - 0.10) * u); g.stroke()
    }
  }

  /* ── Fable 寓言：翻开的书里走出一只金线画的狐狸，抬头看月亮 ── */
  var FOX = [
    [[26, 90], [21, 80], [21, 68], [26, 56], [34, 46], [40, 38], [43, 31]],                               // 背
    [[43, 31], [41, 24], [41, 16], [42, 9]], [[42, 9], [47, 13], [51, 19]],                                // 后耳
    [[51, 19], [53, 13], [56, 8]], [[56, 8], [58, 14], [59, 20]],                                          // 前耳
    [[59, 20], [65, 20], [72, 18], [78, 15]], [[78, 15], [77, 19], [71, 25], [64, 30], [59, 33]],          // 额头、鼻子、下巴
    [[59, 33], [57, 40], [58, 48], [60, 58], [60, 70], [59, 82], [59, 90]], [[59, 90], [65, 90], [66, 87], [62, 85]],      // 胸、前腿
    [[53, 56], [53, 68], [52, 80], [51, 90]], [[51, 90], [57, 90]],                                        // 另一条前腿
    [[30, 66], [38, 62], [45, 67], [47, 76], [44, 85], [38, 90]], [[38, 90], [48, 90]],                    // 后腿
    [[26, 88], [14, 90], [4, 83], [1, 70], [6, 58], [14, 52]], [[14, 52], [15, 62], [19, 70], [22, 74]],   // 尾巴
    [[5, 62], [10, 62], [15, 60]], [[61, 25.5], [64, 24], [67, 24.5]]            // 尾尖、眼睛
  ].map(function (p) { return curve(p) })
  function fable(g, u, k, t, tint) {
    var ox = -0.33, oy = -0.42, s = 0.0072, line = css(mix(GOLD, PALE, 0.25)), bob = 0.004 * Math.sin(t * 1.3)
    /* 月亮 */
    var mk = smooth(0.45, 0.8, k), mx = 0.36, my = -0.43
    glow(g, mx * u, my * u, 0.20 * u, tint, 0.62 * mk)
    g.globalAlpha = 0.92 * mk; g.fillStyle = css(mix(PALE, tint, 0.25)); g.beginPath(); g.arc(mx * u, my * u, 0.095 * u, 0, TAU); g.fill()
    ;[[-0.03, -0.02, 0.022], [0.035, 0.02, 0.015], [0.0, 0.045, 0.012], [0.03, -0.045, 0.010]].forEach(function (c) { g.globalAlpha = 0.20 * mk; g.fillStyle = css(mix(tint, [0.2, 0.2, 0.4], 0.5)); g.beginPath(); g.arc((mx + c[0]) * u, (my + c[1]) * u, c[2] * u, 0, TAU); g.fill() })
    /* 书 */
    ;[-1, 1].forEach(function (d) {
      for (var i = 0; i < 4; i++) { var y = 0.30 + i * 0.020; stroke(g, curve([[-0.02, y + 0.03], [-0.02 + d * 0.14, y - 0.035], [-0.02 + d * 0.32, y - 0.020], [-0.02 + d * 0.44, y + 0.015]].map(function (v) { return [v[0] * u, v[1] * u] })), smooth(i * 0.03, 0.22 + i * 0.03, k), (i === 0 ? 0.011 : 0.006) * u, line, i === 0 ? 1 : 0.6) }
      stroke(g, [[(-0.02 + d * 0.44) * u, 0.315 * u], [(-0.02 + d * 0.44) * u, 0.375 * u]], smooth(0.1, 0.3, k), 0.007 * u, line, 0.8, true)
    })
    /* 从书页升起来的光 */
    g.save(); g.translate(-0.02 * u, 0.10 * u); g.scale(0.62, 1); glow(g, 0, 0, 0.52 * u, GOLD, 0.34 * smooth(0.1, 0.5, k)); g.restore()
    FOX.forEach(function (p, i) {
      var tail = i === 13 || i === 14 || i === 15, sway = tail ? Math.sin(t * 1.6) * 0.012 : 0
      var q = p.map(function (v) { var far = tail ? clamp((88 - v[1]) / 36, 0, 1) : 0; return [(ox + v[0] * s + sway * far) * u, (oy + v[1] * s * 0.98 + bob * (v[1] < 60 ? 1 : 0)) * u] })
      stroke(g, q, smooth(0.18 + i * 0.032, 0.40 + i * 0.032, k), 0.0115 * u, line, 1)
    })
    /* 星星 */
    for (var n = 0; n < 11; n++) { var a = n * 2.4, r = 0.30 + (n * 0.618 % 1) * 0.24; glow(g, (Math.cos(a) * r * 1.05 + 0.02) * u, (Math.sin(a) * r * 0.8 - 0.26) * u, (0.012 + (n % 3) * 0.006) * u, PALE, smooth(0.5, 1, k) * (0.35 + 0.5 * Math.pow(Math.sin(t * 0.9 + n), 2))) }
  }

  var ART = { haiku: haiku, sonnet: sonnet, opus: opus, fable: fable }
  window.ClaudeModels = {
    list: [
      { id: 'haiku', name: 'Haiku', ver: '5.5', cn: '俳句', line: '十七个音，说完一件事。', note: '日本的短诗，三行，五、七、五个音。', tint: [0.62, 0.83, 0.84] },
      { id: 'sonnet', name: 'Sonnet', ver: '5.6', cn: '十四行诗', line: '十四行，每一行都押着韵。', note: '欧洲的格律诗，常以两行对句收尾。', tint: [0.95, 0.52, 0.45] },
      { id: 'opus', name: 'Opus', ver: '5.6', cn: '作品', line: '一部完整的大作品。', note: '拉丁语里的「作品」，也用来给乐曲编号。', tint: [0.98, 0.66, 0.30] },
      { id: 'fable', name: 'Fable', ver: '5.2', cn: '寓言', line: '借一只狐狸，讲一个道理。', note: '很短的故事，主角常是动物，结尾藏着意思。', tint: [0.62, 0.70, 0.98] }
    ],
    draw: function (id, g, w, h, k, t, tint) { g.save(); g.translate(w / 2, h / 2); g.lineCap = 'round'; ART[id](g, Math.min(w / 1.12, h / 1.22), k, t, tint); g.restore(); g.globalAlpha = 1 }
  }
})()
