import type { EngineInterface, Register, ThemeSetArgs, Timer } from 'claude-code'

import { moveMenu, readApp, readModels, readQuota, reason, setEffort, setModel } from './app'
import { makeColors } from './make-colors.js'
import { begin, CHANGED, doze, host, newMotion, play, pose, stop, touch, work } from './motion'
import type { Motion } from './motion'
import { readPlan, standing } from './plan'
import type { Plan } from './plan'
import { colorOf, fromEngine, gauge, HEIGHT, merge, replace, sayRest, sayUsed, usedAt, warn, WIDTH } from './quota'
import type { Quota } from './quota'
import { blank, bloom, card, column, ground, icon, live, MODELS, still, THREADS } from './scene'
import type { Column, Model } from './scene'
import { beckon } from './sword'
import type { Blade } from './sword'

// 半边脸做整窗背景，从窗口最左边开始。应用的背景只收矢量图，原画由启动器留在后面的那一份用显卡画，这里铺底色、告诉它发生了什么；
// 它不在的时候，才用这里描成矢量的那张（scene.ts），动作也自己递（motion.ts）；
// 输入框上方选模型和思考强度，和应用右下角的菜单是同一份；照套餐标出「不建议选」，写着套餐额度用了多少；/startup 再放一遍开屏。
// 桌宠（/pet）是 sunflower.exe 的另一份，这里把「在写、写完了、等你点头」记给它看；换模型时叫她来拔剑（sword.ts）
// 开屏动画由桌面图标的启动器来放
const SCENE = 'half-face'
// 桌宠照着这个颜色的字找石头该摆在哪儿（Sword.cs 的 Gold），要改一起改
const GOLD = '#ffd98a'
const AMBER = '#e3a857'
/**
 * 从最暗到最亮。veil 是盖在画上的暗纱。没有显卡时应用的暗纱最薄只到七成，再要亮，只能把画本身调亮（gain）；
 * 有显卡时暗纱可以更薄（thin）
 */
const LEVELS = [
  { veil: 0.9, gain: 1, thin: 0.85 },
  { veil: 0.8, gain: 1, thin: 0.7 },
  { veil: 0.7, gain: 1, thin: 0.55 },
  { veil: 0.7, gain: 1.4, thin: 0.42 },
  { veil: 0.7, gain: 1.9, thin: 0.3 },
] as const
const FIRST = 2
const SHOW_MS = 9000
const FOLD_MS = 90_000
/** 套餐额度多久再读一次 */
const COUNT_MS = 5 * 60_000
const EFFORTS = [
  ['low', '低'],
  ['medium', '中'],
  ['high', '高'],
  ['xhigh', '超高'],
  ['max', '最高'],
] as const

const { theme } = makeColors({
  label: 'Sunflower night',
  only: 'dark',
  roles: { accent: '#d99a3c', danger: '#d2553f', success: '#7fa65a', warning: '#d9a441', pro: '#a98bd6' },
  dark: {
    gray: {
      anchors: {
        'surface-0': '#0d0d17',
        'surface-1': '#14131e',
        'surface-2': '#1b1925',
        'surface-3': '#211e2b',
        'text-primary': '#fffaf2',
        'text-secondary': '#f0e5d6',
        'text-muted': '#c9baa8',
      },
    },
  },
})

const at = (level: number) => LEVELS[level] ?? LEVELS[FIRST]
const look = (level: number, isSoft: boolean): ThemeSetArgs => ({
  colors: theme,
  overrideColorScheme: 'dark',
  backdrop: { scene: SCENE, glass: { blur: 2, tint: '#0b0c15', opacity: isSoft ? at(level).veil : at(level).thin } },
})

const idOf = (name: string): string | undefined => MODELS.find(m => name.toLowerCase().includes(m.id))?.id
const versionOf = (id: string | undefined): string => /-(\d+)-(\d{1,2})(?!\d)/.exec(id ?? '')?.slice(1).join('.') ?? ''

/** 刚发生了什么：在写、写完了、歇着（刚进来、被打断）、换了模型 */
type Act = 'work' | 'done' | 'rest' | 'mark'
/** 桌宠要知道的：在写、写完了、歇着、等人点头 */
type News = 'work' | 'done' | 'rest' | 'ask'

/** 「utc+5:30」「+9」「-3」→ 比 UTC 早几小时；看不懂、超出范围回 undefined */
export function readZone(said: string): number | undefined {
  const m = /^(?:utc|gmt)?\s*([+-]?)\s*(\d{1,2})(?::([0-5]\d))?$/i.exec(said.replace(/[−–]/g, '-').replace('＋', '+'))
  if (m === null) return undefined
  const zone = (m[1] === '-' ? -1 : 1) * (Number(m[2]) + Number(m[3] ?? 0) / 60)

  return zone >= -12 && zone <= 14 ? zone : undefined
}

export function nameZone(zone: number): string {
  const a = Math.abs(zone)
  const m = Math.round((a % 1) * 60)

  return `UTC${zone < 0 ? '-' : '+'}${Math.floor(a)}${m === 0 ? '' : `:${String(m).padStart(2, '0')}`}`
}

/** 选模型那一条：收着、展开、刚换过；还有背景她怎么动 */
type Board = {
  motion: Motion
  /** 第几档亮；负的是关掉了 */
  level: number
  /** 会话叫什么，窗口标题上也是它：开着好几个会话时，那一份靠它认出该听谁的 */
  title: string | undefined
  /** 一件一件按先后写 */
  told: Promise<void>
  plan: Plan | undefined
  /** 套餐额度；还没读到是 undefined，不按套餐算的账号是空的 */
  quota: readonly Quota[] | undefined
  /** 上次读到、下次该读，各是什么时候；连着几次没读到 */
  counted: number
  due: number
  misses: number
  /** 现在几点，照它算还有多久恢复；画面上额度写着什么，变了才重画 */
  now: number
  said: string
  model: string | undefined
  previous: string | undefined
  effort: string | undefined
  /** 每一家在应用菜单里的全名 */
  ids: Record<string, string>
  /** 引擎正在用的那个的全名，版本号照它写 */
  name: string | undefined
  /** 应用的菜单上一次说的是哪个。真正干活的是引擎，这一条显示的是引擎的 */
  app: string | undefined
  /** 引擎和应用的菜单说的不一样：从什么时候起、是不是菜单先变的、已经拨过几次 */
  apart: { at: number; isMenuFirst: boolean; tries: number } | undefined
  /** 正在换到哪个，还没定；attempt 是第几次点，又点了别的，前一次的结果就不算了 */
  trying: string | undefined
  attempt: number
  /** 没换成，为什么 */
  failed: string | undefined
  isBandOn: boolean
  isOpen: boolean
  /** 石头里的剑在哪儿；wide 是这一条多宽，光往两边扫开时用 */
  sword: Blade
  wide: number
  /** 剑还没拔出来，人就等不及先展开了 */
  isEarly: boolean
  isShowing: boolean
  asked: string | undefined
  /** 换个数，图案就从头画一遍；opened 是展开时的那个数 */
  turn: number
  opened: number
  ticks: number
  fold: Timer | undefined
  isFresh: boolean
  /** 上次看那一份还在不在、上次叫它，各是什么时候 */
  heeded: number
  called: number
}

function redraw($: EngineInterface): void {
  $.ui.invalidate('ui.render')
}

function close($: EngineInterface, b: Board): void {
  if (b.sword === 'out') void sheathe($, b).catch(() => undefined)
  b.fold?.cancel()
  b.isOpen = false
  b.isShowing = false
  b.asked = undefined
  b.failed = undefined
  redraw($)
}

function open($: EngineInterface, b: Board, asked?: string): void {
  b.turn += 1
  b.opened = b.turn
  b.quota = b.quota?.map(q => ({ ...q, was: 0 }))
  if (b.now - b.counted > 30_000) b.due = 0
  b.isOpen = true
  b.isShowing = false
  b.asked = asked
  b.failed = undefined
  touch($, b.motion)
  redraw($)
  // 额度可能刚开、菜单可能刚更新，展开时再看一眼
  void refresh($, b).catch(() => undefined)
  b.fold?.cancel()
  b.fold = $.clock.after(FOLD_MS, () => close($, b))
}

/** 点「换一个」：字的正上方长出一堆石头，桌宠跳过来把剑拔走，画面就展开。她不在、来不了，或者等不及又点了一下，直接展开 */
async function pull($: EngineInterface, b: Board): Promise<void> {
  if (b.isOpen || b.sword !== 'in') {
    // 她还在路上、剑还在飞回去：不等了，那边自己演完
    b.isEarly = true

    return open($, b)
  }
  b.sword = 'called'
  b.isEarly = false
  touch($, b.motion)
  redraw($)
  const isOut = await beckon($, 'pull', b.wide).catch(() => false)
  b.sword = isOut ? 'out' : 'in'
  if (!b.isEarly) open($, b)
  else if (isOut && !b.isOpen) await sheathe($, b)
}

/** 收起了：先换回平常那一条，石头在它上面，等剑飞回来插好 */
async function sheathe($: EngineInterface, b: Board): Promise<void> {
  b.sword = 'back'
  b.turn += 1
  await beckon($, 'back', b.wide).catch(() => false)
  b.sword = 'in'
  redraw($)
}

/**
 * 主题马上就到。对话刚打开、主题还没来的那一会儿，整张脸是启动器留在后面的那一份画的；
 * 先跟它说一声，它好在背景出来的那一刻让开。只管写，不等，不耽误主题
 */
async function dawn($: EngineInterface): Promise<void> {
  const [home, entry, when] = await Promise.all([$.env.get('USERPROFILE'), $.env.get('CLAUDE_CODE_ENTRYPOINT'), $.clock.now()])
  if (home === undefined || entry !== 'claude-desktop') return
  await $.fs.write(`${home}/.claude/sunflower-act.json`, JSON.stringify({ act: 'dawn', at: when }))
}

/** 告诉启动器留在后面的那一份刚发生了什么，动作由它来放。写不成也不耽误别的 */
function tell($: EngineInterface, b: Board, act: Act): void {
  if (!b.motion.isHosted || (!b.motion.isSoft && !b.motion.isPlain) || b.level < 0) return
  b.told = b.told.then(() => writeAct($, b, act)).catch(() => undefined)
}

async function writeAct($: EngineInterface, b: Board, act: Act): Promise<void> {
  const [home, when] = await Promise.all([$.env.get('USERPROFILE'), $.clock.now()])
  if (home === undefined || b.level < 0) return
  await $.fs.write(`${home}/.claude/sunflower-act.json`, JSON.stringify({ title: b.title, act, at: when }))
}

/** 记给桌宠看：哪个会话怎么了。她在不在都记，一个小文件；会话会改名，靠编号认 */
function news($: EngineInterface, b: Board, act: News): void {
  b.told = b.told.then(async () => {
    const [home, entry, when, id] = await Promise.all([$.env.get('USERPROFILE'), $.env.get('CLAUDE_CODE_ENTRYPOINT'), $.clock.now(), $.session.id().catch(() => undefined)])
    if (home === undefined || entry !== 'claude-desktop') return
    await $.fs.write(`${home}/.claude/sunflower-news.json`, JSON.stringify({ id, title: b.title, act, at: when }))
  }).catch(() => undefined)
}

async function refresh($: EngineInterface, b: Board): Promise<void> {
  b.plan = await readPlan($).catch(() => undefined)
  if (Object.keys(b.ids).length === 0) b.ids = await readModels($)
  redraw($)
}

/** 每秒来一次：该读额度了就去读；画面上那几个字变了（又过了一分钟、说话时听到了新的）就重画 */
async function count($: EngineInterface, b: Board): Promise<void> {
  const said = b.isOpen ? (b.quota ?? []).map(q => `${usedAt(q, b.now)} ${sayRest(q, b.now)}`).join() : (warn(b.quota, b.now, b.model)?.text ?? '')
  if (said !== b.said) {
    b.said = said
    redraw($)
  }
  if (b.now < b.due || b.motion.isAsleep || (!b.isBandOn && !b.isOpen)) return
  b.due = b.now + COUNT_MS
  const fresh = await readQuota($).catch(() => undefined)
  if (fresh === undefined) {
    // 刚打开，应用的工具还没接上：过两秒再问，还没有就隔久一点
    b.due = b.now + Math.min(COUNT_MS, 2000 * 2 ** b.misses)
    b.misses += 1

    return
  }
  b.quota = replace(b.quota, fresh)
  b.counted = b.now
  b.misses = 0
  // 到了恢复的时刻，马上再读一次
  b.due = Math.min(b.now + COUNT_MS, ...fresh.flatMap(q => (q.until !== undefined && q.until > b.now ? [q.until + 3000] : [])))
}

/** 不管从哪儿换的（点这里、点应用自己的菜单、输 /model），都把那幅图案画出来 */
function changed($: EngineInterface, b: Board, id: string): void {
  b.previous = b.model
  b.model = id
  // 应用还没说过话（刚打开，工具没接上）：它的菜单还停在换之前的那个
  b.app ??= b.previous
  b.isFresh = true
  b.turn += 1
  b.asked = undefined
  b.failed = undefined
  b.isShowing = !b.isOpen
  touch($, b.motion)
  redraw($)
  play($, b.motion, CHANGED)
  tell($, b, 'mark')
  b.fold?.cancel()
  // 在展开的那几栏里选的，让新图案画完再收；在别处换的，单独弹出来一会儿
  b.fold = $.clock.after(b.isOpen ? 3200 : SHOW_MS, () => close($, b))
}

async function choose($: EngineInterface, b: Board, id: string): Promise<void> {
  if (id === b.model && b.trying === undefined) return close($, b)
  if (id === b.trying) return
  // 额度可能刚开：要拦的时候再看一眼
  if (standing(b.plan, id) === 'no') b.plan = (await readPlan($).catch(() => undefined)) ?? b.plan
  if (standing(b.plan, id) === 'no' && b.asked !== id) {
    b.asked = id
    b.failed = undefined
    redraw($)

    return
  }
  const mine = (b.attempt += 1)
  const isOutside = standing(b.plan, id) === 'no'
  b.trying = id
  b.failed = undefined
  redraw($)
  let said: { text: string; isError: boolean }
  try {
    if (b.ids[id] === undefined) b.ids = { ...(await readModels($)), ...b.ids }
    said = await setModel($, id, b.ids[id], isOutside)
  } catch (error) {
    said = { text: String(error), isError: true }
  }
  if (b.attempt !== mine) return
  b.trying = undefined
  if (!said.isError) return changed($, b, id)
  b.asked = undefined
  b.failed = reason(said.text, MODELS.find(m => m.id === id)?.name ?? id, isOutside)
  $.ui.toast(b.failed)
  redraw($)
}

/**
 * 开屏里选的模型。会话刚起来时应用的工具还没接上，等它接上再换，菜单和引擎才一起变，换不成也当场知道；
 * 二十秒还没接上，就只换引擎
 */
async function take($: EngineInterface, b: Board, id: string): Promise<void> {
  if (id === b.model) return
  const mine = (b.attempt += 1)
  const until = (await $.clock.now()) + 20_000
  b.trying = id
  redraw($)
  while (b.ids[id] === undefined && (await $.clock.now()) < until) {
    b.ids = { ...(await readModels($)), ...b.ids }
    if (b.ids[id] === undefined) await $.clock.sleep(1000)
    // 等的这一会儿点了别的
    if (b.attempt !== mine) return
  }
  b.trying = undefined
  await choose($, b, id)
}

async function think($: EngineInterface, b: Board, level: string): Promise<void> {
  const kept = b.effort
  if (level === kept) return
  b.effort = level
  b.turn += 1
  touch($, b.motion)
  redraw($)
  const said = await setEffort($, level)
  if (said.isError) {
    b.effort = kept
    $.ui.toast(said.text)
    redraw($)
  }
}

/**
 * 和应用右下角的菜单对一对。真正干活的是引擎，它换了才算换了，这一条跟着它；菜单和它不一样，就把菜单拨过来。
 * 菜单先变的（有人点了它），多等一会儿：引擎跟上了就好，不收的话菜单自己会改回去
 */
async function sync($: EngineInterface, b: Board): Promise<void> {
  b.ticks += 1
  const { turn } = b
  const now = await $.clock.now()
  b.now = now
  doze($, b.motion, now)
  void heed($, b, now).catch(() => undefined)
  void count($, b).catch(() => undefined)
  const isTime = b.isOpen || b.apart !== undefined || idOf(await $.session.model()) !== b.model || b.ticks % (b.motion.isAsleep ? 12 : 2) === 0
  const state = isTime ? await readApp($) : undefined
  if (state !== undefined) {
    if (state.title !== b.title) {
      // 新会话说到一半才起名字，改名也是：用新名字再报一遍，那边认的是名字
      b.title = state.title
      tell($, b, b.motion.isWorking ? 'work' : 'rest')
    }
    if (state.effort !== b.effort) {
      b.effort = state.effort
      redraw($)
    }
  }
  const name = await $.session.model()
  const engine = idOf(name)
  // 正在换，或者就在看的这一会儿换了：这一趟看到的不算，下一秒再看
  if (engine === undefined || b.trying !== undefined || b.turn !== turn) return
  if (name !== b.name) {
    b.name = name
    redraw($)
  }
  const menu = idOf(state?.model ?? '')
  if (menu !== undefined) {
    const isMenuFirst = menu !== b.app
    b.app = menu
    if (menu === engine) b.apart = undefined
    // 正在干活、只有引擎变了：多半是哪条命令自带的模型，干完就变回来，不理它
    else if (engine !== b.model && b.motion.isWorking) return void (b.apart = undefined)
    else b.apart ??= { at: now, isMenuFirst, tries: 0 }
  }
  const isDue = b.apart !== undefined && now - b.apart.at > (b.apart.isMenuFirst ? 20_000 : 1500) * 3 ** b.apart.tries
  if (b.model === undefined) b.model = engine
  else if (engine !== b.model && (b.apart === undefined || isDue)) changed($, b, engine)
  if (isDue) await align($, b, name)
}

/** 把应用的菜单拨到引擎真正在用的那个。拨不动就隔久一点再拨，拨过六次就算了 */
async function align($: EngineInterface, b: Board, name: string): Promise<void> {
  // 套餐外的不拨：应用会去问服务器，被拒绝，再弹一句
  if (b.apart === undefined || b.apart.tries >= 6 || standing(b.plan, idOf(name) ?? '') === 'no') return
  b.apart = { ...b.apart, tries: b.apart.tries + 1 }
  await moveMenu($, name.replace(/\[.*$/, ''))
}

/** 有人输了 /model，应用不知道：马上替它把菜单拨过去。命令回了话，引擎要过零点几秒才真的变 */
async function follow($: EngineInterface, b: Board): Promise<void> {
  const before = b.model
  let name = await $.session.model()
  for (const ms of [100, 200, 300, 500, 900]) {
    if (idOf(name) !== before) break
    await $.clock.sleep(ms)
    name = await $.session.model()
  }
  const engine = idOf(name)
  if (engine === undefined || engine === before || b.trying !== undefined) return
  if (engine !== b.model) changed($, b, engine)
  const menu = idOf((await readApp($))?.model ?? '')
  if (menu === undefined || menu === engine) return
  b.app = menu
  b.apart = { at: await $.clock.now(), isMenuFirst: false, tries: 0 }
  await align($, b, name)
}

/** 把亮暗告诉启动器留在后面的那一份，侧栏和背景才接得上；关掉了也告诉它，它就什么都不画。不在桌面端就没有它，回 false */
async function tellSide($: EngineInterface, level: number): Promise<boolean> {
  const home = await $.env.get('USERPROFILE')
  if (home === undefined || (await $.env.get('CLAUDE_CODE_ENTRYPOINT')) !== 'claude-desktop') return false
  await $.fs.write(`${home}/.claude/sunflower-theme.json`, JSON.stringify(level < 0 ? { off: true } : { veil: at(level).veil, gain: at(level).gain }))

  return true
}

/** 那一份每二十秒报一次平安。一分多钟没有音讯就再叫一次（一分钟最多一次）；叫不来，就换回自己这张画，不让背景空着 */
async function heed($: EngineInterface, b: Board, now: number): Promise<void> {
  if (!b.motion.isPlain || b.level < 0 || now - b.heeded < 15_000) return
  b.heeded = now
  const home = await $.env.get('USERPROFILE')
  let at = 0
  try {
    at = Number((JSON.parse(String(await $.fs.read(`${home}/.claude/sunflower-side.json`))) as { at?: number }).at)
  } catch {
    // 还没写过，或者正在写
  }
  if (now - at > 75_000 && now - b.called > 60_000) await startSide($, b)
}

/**
 * 那一份没开着就开一个（已经开着的会自己退）。退 4 是整张脸都由它画；0 是旧版的，只放动作；3 是应用自己用显卡放，用不着它；别的都算没有，画和动作都自己来。
 * 结果记下来，下次一打开就照着办，不用等它回话
 */
async function startSide($: EngineInterface, b: Board): Promise<void> {
  let isThere = false
  let isPlain = false
  b.heeded = b.called = await $.clock.now()
  if (await tellSide($, b.level).catch(() => false)) {
    try {
      const { exitCode } = await $.process.run([`${$.plugin.root}/sunflower.exe`, '/side', 'full'], { timeoutMs: 15000 })
      isPlain = exitCode === 4
      isThere = isPlain || exitCode === 0
    } catch {
      // 没有这个程序，或者叫不起来
    }
    await Promise.all([$.store.set('hosted', isThere), $.store.set('plain', isPlain)])
  }
  host($, b.motion, isThere, isPlain)
  if (!isThere) return
  if (b.title === undefined) b.title = (await readApp($))?.title
  tell($, b, b.motion.isWorking ? 'work' : 'rest')
}

export const register: Register = on => {
  const motion = newMotion()
  const b: Board = {
    motion,
    level: FIRST,
    title: undefined,
    told: Promise.resolve(),
    plan: undefined,
    quota: undefined,
    counted: 0,
    due: 0,
    misses: 0,
    now: 0,
    said: '',
    model: undefined,
    previous: undefined,
    effort: undefined,
    ids: {},
    name: undefined,
    app: undefined,
    apart: undefined,
    trying: undefined,
    attempt: 0,
    failed: undefined,
    isBandOn: true,
    isOpen: false,
    sword: 'in',
    wide: 900,
    isEarly: false,
    isShowing: false,
    asked: undefined,
    turn: 0,
    opened: 0,
    ticks: 0,
    fold: undefined,
    isFresh: false,
    heeded: 0,
    called: 0,
  }

  on('session.start', async ($, e, next) => {
    // 主题最先挂上，一进对话就看得见；别的都往后放
    const [kept, card3d, wasHosted, wasPlain, name] = await Promise.all([$.store.get('level'), $.store.get('gpu'), $.store.get('hosted'), $.store.get('plain'), $.session.model()])
    b.level = typeof kept === 'number' ? kept : FIRST
    motion.isSoft = card3d !== true
    motion.isHosted = wasHosted === true
    motion.isPlain = wasPlain === true
    motion.gain = at(b.level).gain
    b.model = idOf(name)
    if (b.level >= 0) {
      void dawn($).catch(() => undefined)
      await $.theme.set(look(b.level, motion.isSoft))
    }
    await Promise.all([
      $.command.register({ name: 'startup', description: '再放一遍 Claude 娘的开屏动画；加上 utc+9 这样的，改天色按哪个时区走', argumentHint: '[utc+8]' }),
      $.command.register({ name: 'pick', description: '选模型和思考强度：在输入框上方展开。off 不再显示那一条，on 再打开', argumentHint: '[on|off]' }),
      $.command.register({ name: 'pet', description: '桌宠：Q 版的 C01 站到任务栏上；off 收起来', argumentHint: '[off]' }),
      $.command.register({ name: 'face', description: '半边脸背景：亮、暗、off 关掉、on 打开', argumentHint: '[亮|暗|off|on]' }),
    ])
    touch($, motion)
    b.isBandOn = (await $.store.get('band')) !== false
    const started = await next(e)

    const later = async () => {
      await refresh($, b)
      if (b.level >= 0) await startSide($, b)
      else await tellSide($, b.level)
      // 应用的窗口是不是用显卡画的，每次都再看一眼。电脑里有显卡不算数，得它真的在用，背景里的动画才会自己动
      const { exitCode } = await $.process.run([`${$.plugin.root}/sunflower.exe`, '/gpu'], { timeoutMs: 20000 })
      const hasCard = exitCode === 0
      if (hasCard === !motion.isSoft) return
      await $.store.set('gpu', hasCard)
      motion.isSoft = !hasCard
      if (b.level >= 0) await $.theme.set(look(b.level, motion.isSoft))
    }
    $.clock.after(300, () => void later().catch(() => undefined))
    $.clock.every(1000, () => void sync($, b).catch(() => undefined))

    // 开屏里点过哪个模型，打开后的第一个会话就用哪个
    const home = await $.env.get('USERPROFILE')
    if ((await $.env.get('CLAUDE_CODE_ENTRYPOINT')) === 'claude-desktop' && home !== undefined) {
      try {
        const pick = JSON.parse(String(await $.fs.read(`${home}/.claude/sunflower-startup.json`))) as { model?: string; at?: number; sure?: boolean }
        const when = Number(pick.at)
        const isNew = (await $.clock.now()) - when < 10 * 60_000 && (await $.store.get('used')) !== when
        const id = MODELS.find(m => m.id === pick.model)?.id
        if (isNew && id !== undefined) {
          await $.store.set('used', when)
          b.plan = await readPlan($).catch(() => undefined)
          b.asked = pick.sure === true ? id : undefined
          if (standing(b.plan, id) === 'no' && pick.sure !== true) open($, b, id)
          else $.clock.after(1200, () => void take($, b, id).catch(() => undefined))
        }
      } catch {
        // 没在开屏里选过，照常
      }
    }

    return started
  })

  on('turn.start', ($, e, next) => {
    if (e.agentId === undefined) {
      work($, motion, true, false)
      tell($, b, 'work')
      news($, b, 'work')
    }

    return next(e)
  })
  on('turn.complete', ($, e, next) => {
    if (e.agentId === undefined) {
      work($, motion, false, e.isAborted)
      tell($, b, e.isAborted ? 'rest' : 'done')
      news($, b, e.isAborted ? 'rest' : 'done')
    }

    return next(e)
  })
  // 每说完一句，引擎都知道额度走到哪儿了，不用专门去问
  on('session.measure', ($, e, next) => {
    if (e.changed.includes('rateLimits')) b.quota = merge(b.quota, fromEngine(e.rateLimits))

    return next(e)
  })
  // 只听，不替人点头
  on('classic.PermissionRequest', ($, e, next) => {
    news($, b, 'ask')

    return next(e)
  })
  on('session.end', async ($, e, next) => {
    if (b.motion.isWorking) news($, b, 'rest')
    await b.told

    return next(e)
  })

  on('ui.render', { component: 'Backdrop' }, ($, e, next) => {
    if ((e.surface !== 'desktop' && e.surface !== 'mobile') || e.props.scene !== SCENE) return next(e)
    const { Svg } = $.ui.resolve(e)
    if (motion.isSoft && !motion.hasOpened) begin($, motion)

    const drawn = motion.isPlain ? ground(b.model, pose(motion).mark, !motion.isSoft, b.isFresh) : motion.isSoft ? still(b.model, pose(motion)) : live(b.model, false, b.isFresh)

    return <Svg source={drawn} alt="Claude 娘的半边脸" isInteractive />
  })

  on('ui.render', { component: 'AbovePrompt' }, ($, e, next) => {
    const isStage = b.sword === 'called' || b.sword === 'back'
    if (e.plugin !== $.plugin.name || e.props.hasSurvey || (!b.isBandOn && !b.isOpen && !isStage)) return next(e)
    const { asked, effort, failed, ids, model, name, plan, trying, turn } = b
    const now = MODELS.find(m => m.id === model)
    const versionIn = (m: Model): string => versionOf(name !== undefined && m.id === model && idOf(name) === model ? name : ids[m.id])
    const is = (m: Model) => standing(plan, m.id)
    // 套餐里没有的排到最后
    const list = [...MODELS.filter(m => is(m) !== 'no'), ...MODELS.filter(m => is(m) === 'no')]
    const tagOf = (m: Model): string => (m.id === trying ? '正在换…' : is(m) === 'no' ? '不建议选' : m.id === model ? '正在用' : is(m) === 'paid' ? '另扣用量额度' : '')
    const ask = MODELS.find(m => m.id === asked)
    const outside = list.filter(m => is(m) === 'no').map(m => m.name)
    const why = failed ?? (ask !== undefined
      ? `${ask.name} 不在 ${plan?.name ?? '当前'} 套餐里，要先开用量额度。你的账号没开，换过去会被拒绝；刚开好的话，再点它一次试试。`
      : outside.length > 0
        ? `${outside.join('、')} 不在 ${plan?.name ?? '当前'} 套餐里，要另开用量额度。`
        : undefined)
    const quota = (b.quota ?? []).map(q => ({ q, used: usedAt(q, b.now), rest: sayRest(q, b.now) }))
    if (e.surface !== 'desktop') {
      if (!b.isOpen) return next(e)
      const { Box, Button, Text } = $.ui.resolve(e)

      return (
        <Box flexDirection="column">
          {list.map(m => (
            <Box gap={1}>
              <Button key={m.id} label={m.name} onPress={() => void choose($, b, m.id).catch(() => undefined)} />
              <Text dimColor={m.id !== model}>{`${tagOf(m) || m.cn}  ${m.line}`}</Text>
            </Box>
          ))}
          <Box gap={1}>
            <Text>思考强度</Text>
            {EFFORTS.map(([id, name]) => (
              <Button key={`effort-${id}`} label={name} dimColor={id !== effort} onPress={() => think($, b, id)} />
            ))}
          </Box>
          {quota.length > 0 && (
            <Box gap={1}>
              <Text>套餐额度</Text>
              {quota.map(({ q, used, rest }) => (
                <Text color={colorOf(used)}>{`${q.label}${sayUsed(used)}${rest === '' ? '' : `，${rest}`}`}</Text>
              ))}
            </Box>
          )}
          {why !== undefined && <Text dimColor>{why}</Text>}
        </Box>
      )
    }
    const { Box, Button, Svg, Text } = $.ui.resolve(e)
    const deep = EFFORTS.findIndex(([id]) => id === effort)
    b.wide = Math.max(300, Math.floor(e.props.bodyColumns * 7.4) - 24)
    if (b.isOpen) {
      // 一格大约 7.4 点宽，四栏正好铺满
      const width = Math.max(128, Math.min(244, Math.floor((e.props.bodyColumns * 7.4) / 4) - 2))
      const height = width < 170 ? 180 : 206
      const partOf = (m: Model): Column => ({ width, height, name: m.name, cn: m.cn, version: versionIn(m), line: m.line, tag: tagOf(m) })

      return (
        <Box flexDirection="column" gap={1} width="100%">
          <Box flexDirection="row" width="100%" overflow="hidden">
            {list.map(m => (
              <Box key={`col-${m.id}`} position="relative" flexShrink={0}>
                <Svg source={column(m.id, m.id === model ? 'on' : 'rest', partOf(m), turn)} alt={m.cn} width={width} height={height} isInteractive={m.id === model} />
                {m.id !== model && (
                  <Box key={`lit-${m.id}`} position="absolute" top={0} left={0} display="none" hover={{ scope: m.id, display: 'flex' }}>
                    <Svg source={column(m.id, 'lit', partOf(m), turn)} alt="" width={width} height={height} isInteractive />
                  </Box>
                )}
                {list.filter(o => o.id !== m.id).map(o => (
                  <Box key={`dim-${m.id}-${o.id}`} position="absolute" top={0} left={0} width="100%" height="100%" display="none" backgroundColor="rgba(11, 12, 21, 0.5)" hover={{ scope: o.id, display: 'flex' }} />
                ))}
                <Box position="absolute" top={0} left={0}>
                  <Button key={m.id} plain label={`${m.name} ${m.cn} ${tagOf(m)}`.trim()} onPress={() => void choose($, b, m.id).catch(() => undefined)}>
                    <Box key={`pad-${m.id}`} backgroundColor={m.id === asked ? 'rgba(226, 142, 66, 0.14)' : undefined} hover={{ scope: m.id, backgroundColor: 'rgba(255, 217, 138, 0.05)' }}>
                      <Svg source={blank(width, height)} alt={m.name} width={width} height={height} />
                    </Box>
                  </Button>
                </Box>
              </Box>
            ))}
          </Box>
          <Box flexDirection="row" alignItems="center" gap={1} width="100%">
            <Text dimColor>思考强度</Text>
            {EFFORTS.map(([id, name], i) => (
              <Button key={`effort-${id}`} plain label={`思考强度 ${name}`} onPress={() => think($, b, id)}>
                <Box
                  key={`step-${id}`}
                  flexDirection="row"
                  alignItems="center"
                  gap={1}
                  borderStyle="round"
                  borderColor={i === deep ? '#d99a3c' : '#3a3444'}
                  hover={{ borderColor: GOLD }}
                  paddingX={1}
                  paddingY={0}
                >
                  <Svg source={bloom(i, i === deep, turn)} alt="" width={30} height={30} />
                  <Text bold={i === deep} color={i === deep ? GOLD : undefined} dimColor={i !== deep}>{name}</Text>
                </Box>
              </Button>
            ))}
            <Box flexGrow={1} />
            <Button key="fold" label="收起" dimColor onPress={() => close($, b)} />
          </Box>
          {quota.length > 0 && (
            <Box flexDirection="row" gap={1} width="100%">
              <Box flexShrink={0}>
                <Text dimColor>套餐额度</Text>
              </Box>
              <Box flexDirection="row" flexWrap="wrap" columnGap={3} flexShrink={1}>
                {quota.map(({ q, used, rest }) => (
                  <Box key={`quota-${q.label}`} flexDirection="row" alignItems="center" gap={1} flexShrink={0}>
                    <Text>{q.label}</Text>
                    <Svg source={gauge(q, b.now, b.opened)} alt="" width={WIDTH} height={HEIGHT} />
                    <Text tabular color={colorOf(used)}>{sayUsed(used)}</Text>
                    {rest !== '' && <Text tabular dimColor>{rest}</Text>}
                  </Box>
                ))}
              </Box>
            </Box>
          )}
          {why !== undefined && <Text dimColor={ask === undefined && failed === undefined} color={ask === undefined && failed === undefined ? undefined : AMBER}>{why}</Text>}
        </Box>
      )
    }
    if (b.isShowing && now !== undefined && !isStage) {
      const back = MODELS.find(m => m.id === b.previous)

      return (
        <Box flexDirection="row" gap={2} alignItems="center" width="100%">
          <Svg source={card(now.id, true, false, turn)} alt={now.cn} width={110} height={120} />
          <Box flexDirection="column" flexGrow={1} flexShrink={1}>
            <Text bold color={GOLD}>{`${now.name} ${versionIn(now)}  ${now.cn}`}</Text>
            <Text>{now.line}</Text>
            <Text dimColor>{now.note}</Text>
            {is(now) === 'no' && <Text color={AMBER}>{`它不在 ${plan?.name ?? '当前'} 套餐里，你的账号也没开用量额度，发出去的话会失败。`}</Text>}
          </Box>
          {is(now) === 'no' && back !== undefined && <Button key="back" label={`换回 ${back.name}`} onPress={() => void choose($, b, back.id).catch(() => undefined)} />}
        </Box>
      )
    }

    const low = warn(b.quota, b.now, model)

    return (
      <Box flexDirection="row" alignItems="center" justifyContent="space-between" gap={2} width="100%">
        <Box flexShrink={0}>
          <Button key="pick" plain label="选模型和思考强度" onPress={() => void pull($, b).catch(() => undefined)}>
            <Box flexDirection="row" alignItems="center" gap={1}>
              {now !== undefined && <Svg source={icon(now.id, turn)} alt={now.cn} width={28} height={28} />}
              <Text bold color={GOLD}>{now === undefined ? '选模型' : `${now.name} ${versionIn(now)}`.trim()}</Text>
              {now !== undefined && <Text color={is(now) === 'no' ? AMBER : undefined} dimColor={is(now) !== 'no'}>{is(now) === 'no' ? '不在当前套餐里' : now.cn}</Text>}
              {deep >= 0 && <Svg source={bloom(deep, true, turn)} alt="思考强度" width={26} height={26} />}
              {deep >= 0 && <Text dimColor>{EFFORTS[deep]?.[1] ?? ''}</Text>}
              <Text dimColor>{trying === undefined ? '· 换一个' : `· 正在换到 ${MODELS.find(m => m.id === trying)?.name ?? ''}…`}</Text>
            </Box>
          </Button>
        </Box>
        {low !== undefined && (
          <Box flexShrink={1} overflow="hidden">
            <Text tabular wrap="truncate-end" color={low.color}>{low.text}</Text>
          </Box>
        )}
        {low === undefined && !motion.isAsleep && (
          <Box flexShrink={1} overflow="hidden">
            <Svg source={THREADS} alt="" width={420} height={28} />
          </Box>
        )}
      </Box>
    )
  })

  on('command.run', { command: 'model' }, async ($, e, next) => {
    const said = await next(e)
    void follow($, b).catch(() => undefined)

    return said
  })

  on('command.run', { command: 'pick' }, async ($, e) => {
    const word = e.args.trim().toLowerCase()
    if (word === 'off' || word === 'on') {
      b.isBandOn = word === 'on'
      await $.store.set('band', b.isBandOn)
      close($, b)

      return { text: b.isBandOn ? '输入框上方又有选模型的那一条了。' : '输入框上方不再显示那一条，/pick 还是能随时展开。' }
    }
    void pull($, b).catch(() => undefined)

    return { text: '在输入框上方展开了，点哪幅换哪个，下面那排花是思考强度。' }
  })

  on('command.run', { command: 'face' }, async ($, e) => {
    const word = e.args.trim().toLowerCase()
    const kept = b.level
    if (word === 'off') b.level = -1 - Math.max(0, kept)
    else if (word === 'on' || word === '') b.level = kept < 0 ? -1 - kept : kept
    else if (word === '亮' || word === '+') b.level = Math.min(LEVELS.length - 1, (kept < 0 ? FIRST : kept) + 1)
    else if (word === '暗' || word === '-') b.level = Math.max(0, (kept < 0 ? FIRST : kept) - 1)
    else return { text: '可以写：/face 亮、/face 暗、/face off、/face on' }
    await $.store.set('level', b.level)
    if (b.level < 0) {
      stop(motion)
      await $.theme.clear()
      await tellSide($, b.level).catch(() => undefined)

      return { text: '半边脸背景关掉了，/face on 再打开。' }
    }
    motion.gain = at(b.level).gain
    const set = await $.theme.set(look(b.level, motion.isSoft))
    redraw($)
    if (kept < 0) await startSide($, b)
    else await tellSide($, b.level).catch(() => undefined)

    return { text: set.isDrawn ? `半边脸背景：第 ${b.level + 1} 档，共 ${LEVELS.length} 档，数字越大越亮。` : `记下了，但现在没有能画背景的窗口（${set.reason}）。` }
  })

  on('command.run', { command: 'pet' }, async ($, e) => {
    const isOff = e.args.trim().toLowerCase() === 'off'
    const { exitCode } = await $.process.run([`${$.plugin.root}/sunflower.exe`, '/pet', ...(isOff ? ['off'] : [])], { timeoutMs: 15000 })
    if (exitCode !== 0) return { text: `没叫动她，退出码 ${exitCode}` }

    return { text: isOff ? '她收起来了，/pet 再叫她出来。' : '她站在任务栏上了。摸头、点一下、拎起来都行，右键有菜单。' }
  })

  on('command.run', { command: 'startup' }, async ($, e) => {
    const said = e.args.trim()
    if (said !== '') {
      const zone = readZone(said)
      if (zone === undefined) return { text: '时区这样写：/startup utc+8、/startup utc-5、/startup utc+5:30' }
      await $.fs.write(`${await $.env.get('USERPROFILE')}/.claude/sunflower-clock.json`, JSON.stringify({ utc: zone }))

      return { text: `记下了，天色按 ${nameZone(zone)} 的钟点走：4 点清晨，8 点白天，16 点傍晚，20 点夜里。` }
    }
    // start 开完就回来，不等动画放完
    const { exitCode } = await $.process.run(['cmd.exe', '/d', '/c', 'start', '', `${$.plugin.root}/sunflower.exe`, '/now'], { timeoutMs: 15000 })

    return { text: exitCode === 0 ? '开屏动画打开了。按 Esc 跳到海报，点金色的 Claude 进来' : `没打开，退出码 ${exitCode}` }
  })
}
