// 只读：在应用的界面包里找字。node 翻.js 列 正则  |  node 翻.js 找 正则 前后多少字 最多几处 [文件名正则]
const fs = require('fs'), APP = process.env.APP || require('child_process').execFileSync('powershell', ['-NoProfile', '-Command', '(Get-AppxPackage Claude).InstallLocation']).toString().trim(), P = APP + '/app/resources/' + (process.env.PKG || 'ion-dist.asar'), fd = fs.openSync(P, 'r'), h = Buffer.alloc(16); fs.readSync(fd, h, 0, 16, 0)
const size = h.readUInt32LE(4), len = h.readUInt32LE(12), j = Buffer.alloc(len); fs.readSync(fd, j, 0, len, 16); const T = JSON.parse(j.toString('utf8')), base = 8 + size, L = []
const walk = (n, p) => { for (const k in n.files) { const e = n.files[k], q = p + '/' + k; if (e.files) walk(e, q); else if (e.offset !== undefined) L.push([q, +e.offset, e.size]) } }; walk(T, '')
const [, , how, re, a, b, f] = process.argv
if (how === '列') { const r = new RegExp(re, 'i'), M = L.filter(x => r.test(x[0])); console.log(L.length, '个文件，符合', M.length); M.sort((x, y) => y[2] - x[2]).slice(0, 40).forEach(x => console.log(x[2], x[0])) } else {
  const r = new RegExp(re, 'g'), w = +a || 160, max = +b || 20, only = new RegExp(f || '\\.(js|css|mjs)$'); let n = 0
  for (const [p, o, s] of L) { if (!only.test(p) || s > 4e7) continue; const B = Buffer.alloc(s); fs.readSync(fd, B, 0, s, base + o); const t = B.toString('utf8'); r.lastIndex = 0; let m; while ((m = r.exec(t)) && n < max) { console.log('## ' + p + ' @' + m.index + '\n' + t.slice(Math.max(0, m.index - w), m.index + m[0].length + w).replace(/\n/g, ' ')); n++; r.lastIndex = m.index + Math.max(m[0].length, w) } if (n >= max) break } }
