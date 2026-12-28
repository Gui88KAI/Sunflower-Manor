import type { EngineInterface, Timer } from 'claude-code'

import { REST } from './scene'
import type { Pose } from './scene'

// 她怎么动。有显卡的机器不用这里，动画写在画里，应用自己流畅地放；
// 整张脸现在由 sunflower.exe 留在后面的那一份画（isPlain）：它画的是原画，应用的背景收不了图片，这里只铺底色。
// 旧版的那一份只会放动作（isHosted），这里放一张静止的画。
// 那一份不在，才用这里的办法一格格递
const AWAKE_MS = 10 * 60_000

/** 等多少毫秒，再换成什么样 */
export type Frame = readonly [number, Partial<Pose>]
// 没有显卡的机器上，应用会把背景里的动画定住，但插件每递一张新的它都换上，换一张约 300 毫秒。
// 所以动作拆成一格一格递过去；眨眼闭上的那一格短些，不然像犯困
const MARKS: readonly Frame[] = [0.35, 0.75, 1.15, 1.55, 2, 2.5].map((mark): Frame => [300, { mark }])
export const BLINK: readonly Frame[] = [
  [0, { lid: 2 }],
  [170, { lid: 0 }],
]
// 说完了：眨一下，看回你，眼里亮一亮，一道光顺着头发走过去
export const DONE: readonly Frame[] = [
  [0, { lid: 2 }],
  [170, { lid: 0, glow: 1, run: 0 }],
  ...[2, 4, 6, 8, -1].map((run): Frame => [300, { run }]),
  [900, { glow: 0.5 }],
]
// 刚进对话：整张脸已经在了，过一会儿眨一下眼，一道光走过头发，算打个招呼
const HELLO: readonly Frame[] = [[1100, {}], ...DONE]
// 换了模型：她抬眼看着那幅图案一笔笔画出来
export const CHANGED: readonly Frame[] = [[0, { mark: 0.1, look: [8, -5] }], ...MARKS, [3200, {}]]
// 正在写的时候，眼睛一行一行地扫
const READING: readonly (readonly [number, number])[] = [
  [3, 3],
  [6, 3],
  [9, 3],
  [2, 4],
  [6, 4],
  [9, 4],
]
const GAPS = [7000, 10_500, 6200, 12_400, 8800]

export type Motion = {
  /** 没有显卡：应用会把背景里的动画定住 */
  isSoft: boolean
  /** 动作有人放了：背景一直是那张静止的画 */
  isHosted: boolean
  /** 连画也有人画了：背景只铺一片底色 */
  isPlain: boolean
  overlay: Partial<Pose>
  gaze: readonly [number, number]
  queue: Frame[]
  timer: Timer | undefined
  run: number
  ticks: number
  /** 背景画出来过了 */
  hasOpened: boolean
  /** 画本身多亮 */
  gain: number
  isWorking: boolean
  /** 十分钟没动静：眨眼和流光都停着 */
  isAsleep: boolean
  lastActive: number
}

export const newMotion = (): Motion => ({
  isSoft: true,
  isHosted: false,
  isPlain: false,
  overlay: {},
  gaze: REST.look,
  queue: [],
  timer: undefined,
  run: 0,
  ticks: 0,
  hasOpened: false,
  gain: 1,
  isWorking: false,
  isAsleep: false,
  lastActive: 0,
})

export const pose = (m: Motion): Pose => (m.isHosted ? { ...REST, gain: m.gain } : { ...REST, look: m.gaze, gain: m.gain, ...m.overlay })

/** 有人在用：十分钟内接着眨眼 */
export function touch($: EngineInterface, m: Motion): void {
  if (m.isHosted && m.isAsleep) $.ui.invalidate('ui.render')
  m.isAsleep = false
  void $.clock.now().then(at => {
    m.lastActive = at
  }, () => undefined)
}

function step($: EngineInterface, m: Motion, mine: number): void {
  const frame = m.queue.shift()
  if (frame === undefined) {
    const before = JSON.stringify(pose(m))
    m.overlay = {}
    if (JSON.stringify(pose(m)) !== before) $.ui.invalidate('ui.render')
    m.timer = $.clock.after(m.isWorking ? 3200 : (GAPS[m.ticks % GAPS.length] ?? 8000), () => void idle($, m, mine).catch(() => undefined))

    return
  }
  m.timer = $.clock.after(frame[0], () => {
    if (mine !== m.run) return
    m.overlay = { ...m.overlay, ...frame[1] }
    $.ui.invalidate('ui.render')
    step($, m, mine)
  })
}

/** 没事的时候：在写就扫下一行，隔几下眨一次眼；十分钟没动静就歇着，不费电 */
async function idle($: EngineInterface, m: Motion, mine: number): Promise<void> {
  const now = await $.clock.now()
  if (mine !== m.run) return
  if (now - m.lastActive > AWAKE_MS) {
    m.timer = undefined
    m.isAsleep = true
    $.ui.invalidate('ui.render')

    return
  }
  m.ticks += 1
  if (m.isWorking && m.ticks % 4 !== 0) {
    m.gaze = READING[m.ticks % READING.length] ?? m.gaze
    m.queue = [[0, {}]]
  } else m.queue = [...BLINK]
  step($, m, mine)
}

/** 放一段，正放着的就停下 */
export function play($: EngineInterface, m: Motion, frames: readonly Frame[]): void {
  if (!m.isSoft || !m.hasOpened || m.isHosted) return
  m.timer?.cancel()
  m.run += 1
  m.overlay = {}
  m.queue = [...frames]
  step($, m, m.run)
}

/** 背景头一回画出来：第一格就是整张画，不用等 */
export function begin($: EngineInterface, m: Motion): void {
  m.hasOpened = true
  touch($, m)
  play($, m, HELLO)
}

/** 动作（isPlain 连画也算上）换人来放，或者收回来自己递 */
export function host($: EngineInterface, m: Motion, isHosted: boolean, isPlain: boolean): void {
  if (m.isHosted === isHosted && m.isPlain === isPlain) return
  const before = JSON.stringify([pose(m), m.isPlain])
  m.timer?.cancel()
  m.timer = undefined
  m.run += 1
  m.queue = []
  m.overlay = {}
  m.isHosted = isHosted
  m.isPlain = isPlain
  if (JSON.stringify([pose(m), isPlain]) !== before) $.ui.invalidate('ui.render')
  play($, m, [])
}

/** 动作有人放的时候，这里没有自己的钟，由外面每秒来问一次：十分钟没动静就歇着 */
export function doze($: EngineInterface, m: Motion, now: number): void {
  if (!m.isHosted || m.isAsleep || m.lastActive === 0 || now - m.lastActive <= AWAKE_MS) return
  m.isAsleep = true
  $.ui.invalidate('ui.render')
}

/** 问了话：眨一下，看向字；说完了：看回你 */
export function work($: EngineInterface, m: Motion, isWorking: boolean, isAborted: boolean): void {
  m.isWorking = isWorking
  m.gaze = isWorking ? (READING[0] ?? REST.look) : REST.look
  touch($, m)
  play($, m, isWorking || isAborted ? BLINK : DONE)
}

export function stop(m: Motion): void {
  m.timer?.cancel()
  m.run += 1
  m.hasOpened = false
}
