import type { SessionRateLimit } from 'claude-code'

/** 套餐额度的一个窗口：写作什么、用了百分之几、什么时候恢复（没开始算就没有）；was 是画面上原先的数，那条线从那儿长过来 */
export type Quota = { label: string; used: number; was: number; until: number | undefined }

/** 用到这么多，收着的时候也提醒 */
const LOW = 80
const NEARLY_OUT = 95
const MINUTE = 60_000

// 应用和引擎各有各的叫法
const NAMES: Record<string, string> = { '5-hour limit': '5 小时', five_hour: '5 小时', 'Weekly · all models': '本周', seven_day: '本周' }

function read(name: unknown, used: unknown, until: unknown): Quota[] {
  if (typeof name !== 'string' || typeof used !== 'number' || !Number.isFinite(used)) return []
  const at = typeof until === 'string' ? Date.parse(until) : Number.NaN

  return [{ label: NAMES[name] ?? name.replace(/^Weekly · /, '本周 '), used: Math.max(0, Math.min(100, Math.floor(used))), was: 0, until: Number.isNaN(at) ? undefined : at }]
}

/** 应用回的那段话。不按套餐算的账号回空的；它自己也没读到，回 undefined */
export function fromApp(text: string): Quota[] | undefined {
  try {
    const { plan } = JSON.parse(text) as { plan?: { status?: string; windows?: { label?: unknown; percentUsed?: unknown; resetsAt?: unknown }[] } }
    if (plan?.status === 'not_applicable') return []

    return plan?.status === 'ok' ? plan.windows?.flatMap(w => read(w.label, w.percentUsed, w.resetsAt)) : undefined
  } catch {
    return undefined
  }
}

export const fromEngine = (limits: readonly SessionRateLimit[]): Quota[] =>
  limits.filter(l => l.kind in NAMES).flatMap(l => read(l.kind, l.percentUsed, l.resetsAt))

/** 刚去读来的，全照它；数变了的，记下原先是多少 */
export const replace = (kept: readonly Quota[] | undefined, fresh: readonly Quota[]): Quota[] =>
  fresh.map(q => {
    const old = kept?.find(o => o.label === q.label)

    return old === undefined ? q : { ...q, was: old.used === q.used ? old.was : old.used }
  })

/**
 * 这个会话说话时顺便听来的。别的会话也在用同一份额度，听来的可能比手上的旧：
 * 上一个窗口的、同一个窗口里反而更少的，都不算
 */
export function merge(kept: readonly Quota[] | undefined, heard: readonly Quota[]): readonly Quota[] {
  if (kept === undefined || kept.length === 0) return heard

  return kept.map(q => {
    const now = heard.find(h => h.label === q.label)
    if (now?.until === undefined) return q
    const later = now.until - (q.until ?? 0)

    return later < -MINUTE || (later < MINUTE && now.used <= q.used) ? q : { ...now, was: q.used }
  })
}

/** 过了恢复的时刻，就从头算了 */
export const usedAt = (q: Quota, now: number): number => (q.until !== undefined && q.until <= now ? 0 : q.used)

export const colorOf = (used: number): string | undefined => (used >= NEARLY_OUT ? '#f4794f' : used >= LOW ? '#f0a24a' : undefined)

export const sayUsed = (used: number): string => (used >= 100 ? '用完了' : `已用 ${used}%`)

export function sayRest(q: Quota, now: number): string {
  const m = Math.floor(((q.until ?? now) - now) / MINUTE)
  if (q.until === undefined || q.until <= now) return ''
  if (m < 1) return '马上恢复'
  const [d, h] = [Math.floor(m / 1440), Math.floor((m % 1440) / 60)]

  return `${d > 0 ? `${d} 天${h > 0 ? ` ${h} 小时` : ''}` : h > 0 ? `${h} 小时${m % 60 > 0 ? ` ${m % 60} 分` : ''}` : `${m} 分钟`}后恢复`
}

/** 收着的时候要不要提醒：挑最紧的那个说。只管某一家模型的，没在用那一家就不提 */
export function warn(quota: readonly Quota[] | undefined, now: number, model: string | undefined): { text: string; color: string } | undefined {
  const about = (q: Quota) => !q.label.startsWith('本周 ') || (model !== undefined && q.label.toLowerCase().includes(model))
  const worst = quota?.filter(q => about(q) && usedAt(q, now) >= LOW).sort((a, b) => b.used - a.used || (b.until ?? 0) - (a.until ?? 0))[0]
  const color = worst === undefined ? undefined : colorOf(worst.used)
  if (worst === undefined || color === undefined) return undefined

  return { text: [`${worst.label}额度${sayUsed(worst.used)}`, sayRest(worst, now)].filter(Boolean).join('，'), color }
}

export const WIDTH = 112
export const HEIGHT = 20

/** 用到哪儿了：一根细金线，走到的地方开着一小朵太阳花。换个 turn 就从头长一遍 */
export function gauge(q: Quota, now: number, turn: number): string {
  const used = usedAt(q, now)
  const color = colorOf(used) ?? '#f3c069'
  const at = (v: number) => Math.round((9 + ((WIDTH - 18) * v) / 100) * 10) / 10
  const [from, to] = [at(q.was), at(used)]
  const ring = (long: number, turned: number) => Array.from({ length: 9 }, (_, i) => `<path transform="rotate(${i * 40 + turned})" d="M0-2C2.1-3.9 1.8-${long - 2.2} 0-${long}C-1.8-${long - 2.2}-2.1-3.9 0-2Z"/>`).join('')

  return `<svg xmlns="http://www.w3.org/2000/svg" id="n${turn}" viewBox="0 0 ${WIDTH} ${HEIGHT}" width="${WIDTH}" height="${HEIGHT}">`
    + `<style>.l,.f{animation:1s cubic-bezier(.2,.7,.2,1) both}.l{transform-origin:1px 0;animation-name:l}.f{animation-name:f}@keyframes l{from{transform:scaleX(${Math.round(((from - 1) / (to - 1)) * 1000) / 1000})}}@keyframes f{from{transform:translateX(${Math.round((from - to) * 10) / 10}px) rotate(${from < to ? -200 : 200}deg)}}</style>`
    + `<g fill="none" stroke-linecap="round"><path d="M1 10H${WIDTH - 1}" stroke="#f3c069" stroke-opacity=".28"/><path class="l" d="M1 10H${to}" stroke="${color}" stroke-width="2"/></g>`
    + `<g transform="translate(${to} 10)"><g class="f" fill="${color}"><g opacity=".55">${ring(9.2, 20)}</g>${ring(8, 0)}<circle r="3.1" fill="#2c1509"/><circle r="1.2" opacity=".6"/></g></g></svg>`
}
