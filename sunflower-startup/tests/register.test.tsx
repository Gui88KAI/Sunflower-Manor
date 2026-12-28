import { expect, mock, test } from 'claude-code/testing'

type Seen = { runs: any[]; news: any[]; asks: any[]; themes: any[]; toasts: string[]; writes: Record<string, string>; acts: any[]; dawns: number[]; store: Map<string, unknown>; model: string; app: { title?: string; model: string; effort: string | undefined }; clock: any; side?: number | 'none'; beat?: number; usage?: unknown; limits: unknown[]; reads: number; pet: Record<string, unknown>; calls: any[] }
/**
 * side：叫 /side 时退出码是几，none 是叫不起来；不写就是 1，画和动作都由插件自己来；beat：那一份上次报平安是几毫秒以前。
 * late：会话正在跑，应用先答应、先改菜单，引擎过这么多毫秒才回话；denies：引擎不收哪几家，菜单会改回去；
 * connects：刚打开时应用的工具要过这么多毫秒才接上；usage：应用的用量表，不写就没有这个工具；limits：引擎听来的额度；reads：读过几次用量表；pet：桌宠最后说的话，不写就是她不在；calls：叫过她什么
 */
type Over = Partial<Seen> & { pick?: string; account?: unknown; entry?: string; now?: number; hasCard?: boolean; isBare?: boolean; refuses?: string; late?: number; denies?: string[]; connects?: number; side?: number | 'none'; beat?: number; isFull?: boolean }

const PRO = { oauthAccount: { organizationType: 'claude_pro', hasExtraUsageEnabled: false }, clientDataCacheSlots: { a: { data: { cedar_lagoon: { 'claude-fable': true } } } } }
const MENU = ['claude-opus-5-6', 'claude-opus-4-8', 'claude-sonnet-5-6', 'claude-fable-5-2', 'claude-haiku-5-5']

/** 站在插件下面的假引擎；app 是假的桌面端，换模型、换强度都经它的会话工具 */
const engine = (on: any, over: Over = {}): Seen => {
  const s: Seen = { runs: [], news: [], asks: [], themes: [], toasts: [], writes: {}, acts: [], dawns: [], store: new Map(), model: 'claude-opus-5-6', app: { model: 'claude-opus-5-6', effort: 'high' }, clock: mock.clock(on, { now: over.now ?? 1_000_000 }), limits: [], reads: 0, pet: { say: 'gone' }, calls: [], ...over }
  const from = s.clock.now()
  const isDenied = (id: string) => (over.denies ?? []).some(d => id.includes(d))
  let due: { at: number; id: string; was?: string } | undefined
  const settle = () => {
    if (due === undefined || s.clock.now() < due.at) return
    // /model 不问服务器就换；应用的那条路要问
    if (due.was !== undefined && isDenied(due.id)) s.app.model = due.was
    else s.model = due.id
    due = undefined
  }
  on('command.register', (_: unknown, e: any) => ({ value: { command: e.name } }))
  on('session.start', (_: unknown, e: any) => ({ cwd: e.cwd }))
  on('session.model', () => (settle(), { value: s.model }))
  on('session.id', () => ({ value: 'one' }))
  on('session.usage', () => ({ value: { startedAt: 0, context: { size: 200_000 }, rateLimits: s.limits } }))
  on('session.measure', (_: unknown, e: any) => ({ changed: e.changed }))
  on('store.get', (_: unknown, e: any) => ({ value: s.store.get(e.key) }))
  on('store.set', (_: unknown, e: any) => (s.store.set(e.key, e.value), { value: undefined }))
  on('theme.set', (_: unknown, e: any) => (s.themes.push(e), { value: { isDrawn: true, requestId: 'theme' } }))
  on('theme.clear', () => (s.themes.push(null), { value: { isDrawn: false, reason: 'cleared' } }))
  on('ui.toast', (_: unknown, e: any) => (s.toasts.push(e.text), { value: undefined }))
  on('env.get', (_: unknown, e: any) => ({ value: ({ USERPROFILE: 'C:/Users/x', CLAUDE_CODE_ENTRYPOINT: over.entry ?? 'claude-desktop' } as Record<string, string>)[e.name] }))
  on('fs.write', (_: unknown, e: any) => {
    const name = String(e.path).split(/[\\/]/).at(-1) ?? ''
    const text = String(e.text ?? e.data ?? e.content)
    if (name === 'sunflower-act.json') {
      if (over.isFull === true) throw new Error('disk is full')
      // dawn 是主题到之前打的招呼，单独记，不和动作混在一起
      const act = JSON.parse(text)
      if (act.act === 'dawn') s.dawns.push(s.themes.length)
      else s.acts.push(act)
    }
    if (name === 'sunflower-news.json') s.news.push(JSON.parse(text))
    if (name === 'sunflower-sword.json') s.calls.push(JSON.parse(text))
    if (name === 'sunflower-sword-pet.json') s.pet = JSON.parse(text)
    s.writes[name] = text

    return { value: undefined }
  })
  on('fs.read', (_: unknown, e: any) => {
    if (/sunflower-side\.json$/.test(String(e.path))) return s.beat === undefined ? { deny: 'no such file' } : { value: JSON.stringify({ draws: true, at: s.clock.now() - s.beat }) }
    if (/sunflower-sword-pet\.json$/.test(String(e.path))) return { value: JSON.stringify(s.pet) }
    const text = /[\\/]\.claude\.json$/.test(String(e.path)) ? (over.account === null ? undefined : JSON.stringify(over.account ?? PRO)) : over.pick

    return text === undefined ? { deny: 'no such file' } : { value: text }
  })
  on('process.run', (_: unknown, e: any) => {
    const last = e.argv.includes('/side') ? '/side' : String(e.argv.at(-1))
    if (last !== '/gpu') s.runs.push(last)
    if (last === '/side' && s.side === 'none') throw new Error('no such program')

    return { value: { exitCode: last === '/gpu' ? (over.hasCard === true ? 0 : 3) : last === '/side' ? (s.side ?? 1) : 0, stdout: '', stderr: '' } }
  })
  on('tool.call', (_: unknown, e: any) => {
    if (over.isBare === true || s.clock.now() - from < (over.connects ?? 0)) throw new Error('no such tool')
    settle()
    const name = String(e.tool).replace('mcp__ccd_session_mgmt__', '')
    if (name === 'get_session') return { result: '', text: JSON.stringify(s.app) }
    if (name === 'get_usage') {
      if (s.usage === undefined) throw new Error('no such tool')
      s.reads += 1

      return { result: '', text: JSON.stringify(s.usage) }
    }
    s.asks.push([name, e.model ?? e.effort])
    if (name === 'set_session_model') {
      if (!MENU.includes(e.model)) return { result: '', isError: true, text: `Unknown model "?". Available: ${MENU.map(m => `"${m}"`).join(', ')}.` }
      if (over.refuses !== undefined) return { result: '', isError: true, text: over.refuses }
      if (s.app.model === e.model) return { result: '', text: `Nothing was changed: this session already uses "${e.model}".` }
      if (over.late !== undefined) {
        due = { at: s.clock.now() + over.late, id: e.model, was: s.app.model }
        s.app.model = e.model
      } else if (isDenied(e.model)) return { result: '', isError: true, text: `This session did not accept the switch to "${e.model}" (API error: 429 Usage credits are required for this model · model not changed). get_session reports the model it has now.` }
      else s.app.model = s.model = e.model
    } else s.app.effort = e.effort

    return { result: '', text: 'Asked' }
  })
  on('turn.start', (_: unknown, e: any) => ({ turnId: e.turnId }))
  on('turn.complete', (_: unknown, e: any) => ({ text: e.answer }))
  on('command.run', { command: 'model' }, (_: unknown, e: any) => {
    s.runs.push(['model', e.args])
    // 真引擎也是这样：先回话，过一小会儿才真的变
    due = { at: s.clock.now() + 200, id: MENU.find(m => m.includes(e.args)) ?? s.model }

    return { text: `Set model to \`${e.args}\` for this session only` }
  })
  on('command.run', { command: 'effort' }, (_: unknown, e: any) => (s.runs.push(['effort', e.args]), { text: 'ok' }))

  return s
}
const START = { cwd: '/', surface: null, isInteractive: false } as const
const BACK = { plugin: 'sunflower-startup', component: 'Backdrop', requestId: 'theme', props: { scene: 'half-face', plugin: 'sunflower-startup', glass: { blur: 2, opacity: 0.7 } } } as const
const BAND = { plugin: 'sunflower-startup', component: 'AbovePrompt', requestId: 'above-prompt', props: { hasSurvey: false, isCollapsed: false, isWorking: false, maxRows: 12, bodyColumns: 126, scroll: { offset: 0, bodyRows: 12 }, view: {} } } as const
const sourceOf = async (ui: any) => String(((await ui.find({ type: 'Svg' })) as any)?.props?.source ?? '')
// 眼睛睁着：眼里那团光在；闭上了就没有
const isAwake = (source: string) => source.includes('cx="205" cy="418"')
const has = async (ui: any, text: RegExp) => (await ui.find({ type: 'Text', text } as any)) != null
const button = async (ui: any, key: string) => (await ui.find({ type: 'Button', key } as any)) != null
const picks = (s: Seen) => s.asks.filter(([name, what]) => name === 'set_session_model' && what !== '?')

test('主题最先挂上，头一格就是整张睁着眼的脸', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  expect(s.themes.length).toBe(1)
  expect(s.themes[0].backdrop.scene).toBe('half-face')
  expect(s.themes[0].backdrop.glass).toEqual({ blur: 2, tint: '#0b0c15', opacity: 0.7 })
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  const first = await sourceOf(ui)
  expect(isAwake(first) && first.length > 90_000 && first.length < 125_000).toBe(true)
  await ui.unmount()
})

test('不碰字体、字号：那是人自己在设置里选的', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  expect(s.themes[0].style).toBe(undefined)
})

test('会眨眼；没人理十分钟就歇着', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  await s.clock.advance(6000)
  const seen: boolean[] = []
  for (let i = 0; i < 130; i++) {
    await s.clock.advance(100)
    seen.push(isAwake(await sourceOf(ui)))
  }
  const band = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(((await band.findAll({ type: 'Svg' })) as any[]).length).toBe(3)
  const shut = seen.filter(v => !v).length
  expect(shut >= 1 && shut <= 6 && seen.at(-1) === true).toBe(true)
  await s.clock.advance(12 * 60_000)
  let changes = 0
  let last = await sourceOf(ui)
  for (let i = 0; i < 60; i++) {
    await s.clock.advance(500)
    const now = await sourceOf(ui)
    if (now !== last) changes += 1
    last = now
  }
  expect(changes).toBe(0)
  expect(((await band.findAll({ type: 'Svg' })) as any[]).length).toBe(2)
  await band.unmount()
  await ui.unmount()
})

test('写的时候看着字，写完看回你，一道光走过头发', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  await s.clock.advance(6000)
  expect((await sourceOf(ui)).includes('translate(0 0)')).toBe(true)
  await $.turn.start({ text: '你好', turnId: 't1' } as any)
  await s.clock.advance(500)
  expect((await sourceOf(ui)).includes('translate(3 3)')).toBe(true)
  await s.clock.advance(3300)
  expect((await sourceOf(ui)).includes('translate(3 3)')).toBe(false)
  await $.turn.complete({ answer: '好', durationMs: 1, isAborted: false, turnId: 't1', reason: 'answer' } as any)
  await s.clock.advance(1000)
  const light = await sourceOf(ui)
  expect(light.includes('stroke="#ffd98a"') && light.includes('translate(0 0)')).toBe(true)
  await s.clock.advance(3000)
  expect((await sourceOf(ui)).includes('stroke="#ffd98a"')).toBe(false)
  await ui.unmount()
})

test('有显卡就自己换成流畅的：动画写在画里，暗纱更薄，记住下次直接用', async ($, on) => {
  const s = engine(on, { hasCard: true })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  expect((await sourceOf(ui)).includes('@keyframes')).toBe(false)
  await s.clock.advance(1500)
  const now = await sourceOf(ui)
  expect(now.includes('@keyframes') && !now.includes('class="in"')).toBe(true)
  expect(s.themes.at(-1).backdrop.glass.opacity).toBe(0.55)
  expect(s.store.get('gpu')).toBe(true)
  await s.clock.advance(5000)
  expect(await sourceOf(ui)).toBe(now)
  await ui.unmount()
})

test('没有显卡：把亮暗写给侧栏那一条，并把它开起来', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(1500)
  expect(JSON.parse(s.writes['sunflower-theme.json'] ?? '{}')).toEqual({ veil: 0.7, gain: 1 })
  expect(s.runs).toEqual(['/side'])
})

test('点一幅，走应用自己的工具换，应用的菜单也跟着变', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  expect(await button(ui, 'haiku')).toBe(false)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  for (const id of ['haiku', 'sonnet', 'opus', 'fable']) expect(await button(ui, id)).toBe(true)
  await ui.press({ key: 'sonnet' } as any)
  await s.clock.advance(50)
  expect(picks(s)).toEqual([['set_session_model', 'claude-sonnet-5-6']])
  expect(s.app.model).toBe('claude-sonnet-5-6')
  await s.clock.advance(4000)
  expect(await has(ui, /^Sonnet 5\.6$/)).toBe(true)
  await ui.unmount()
})

test('在应用右下角的菜单里换，这边一两秒内跟上，图案弹出来，背景也跟着画', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  const back = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  const band = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await s.clock.advance(6000)
  s.app = { model: 'claude-sonnet-5-6', effort: 'max' }
  await s.clock.advance(2100)
  // 菜单先变了，引擎还没点头：不急着说换好了
  expect(await has(band, /十四行，每一行都押着韵/)).toBe(false)
  s.model = 'claude-sonnet-5-6'
  await s.clock.advance(1050)
  expect(await has(band, /十四行，每一行都押着韵/)).toBe(true)
  await s.clock.advance(900)
  expect((await sourceOf(back)).includes('translate(8 -5)')).toBe(true)
  await s.clock.advance(9500)
  expect(await has(band, /^最高$/)).toBe(true)
  await s.clock.advance(4000)
  expect(picks(s).length).toBe(0)
  await band.unmount()
  await back.unmount()
})

test('输 /model 换的，应用那边没跟上，就替它拨过去', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(3000)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  s.model = 'claude-haiku-5-5'
  await s.clock.advance(5000)
  expect(picks(s)).toEqual([['set_session_model', 'claude-haiku-5-5']])
  expect(s.app.model).toBe('claude-haiku-5-5')
  expect(await has(ui, /^Haiku 5\.5  俳句$/)).toBe(true)
  await ui.unmount()
})

test('输 /model：马上替应用拨过去，紧接着发的那句话也用新的', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(3000)
  await $.command.run({ command: 'model', args: 'sonnet' } as any)
  await s.clock.advance(400)
  expect(picks(s)).toEqual([['set_session_model', 'claude-sonnet-5-6']])
  expect(s.app.model).toBe('claude-sonnet-5-6')
  await s.clock.advance(5000)
  expect(picks(s).length).toBe(1)
})

test('思考强度：一排五朵花，点哪档换哪档；应用不收就退回来', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(await has(ui, /^高$/)).toBe(true)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  for (const id of ['low', 'medium', 'high', 'xhigh', 'max']) expect(await button(ui, `effort-${id}`)).toBe(true)
  await ui.press({ key: 'effort-max' } as any)
  await s.clock.advance(50)
  expect(s.app.effort).toBe('max')
  expect(s.asks.at(-1)).toEqual(['set_session_effort', 'max'])
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(50)
  expect(await has(ui, /^最高$/)).toBe(true)
  await ui.unmount()
})

test('套餐里没有的模型标出来，点一下先说明，再点才换', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  const sources = ((await ui.findAll({ type: 'Svg' })) as any[]).map(v => String(v.props?.source ?? '')).filter(v => v.includes('>Fable<'))
  expect(sources.length > 0 && sources.every(v => v.includes('不建议选'))).toBe(true)
  expect(await has(ui, /Fable 不在 Pro 套餐里/)).toBe(true)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(50)
  expect(picks(s).length).toBe(0)
  expect(await has(ui, /换过去会被拒绝；刚开好的话，再点它一次试试/)).toBe(true)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(50)
  expect(picks(s)).toEqual([['set_session_model', 'claude-fable-5-2']])
  await ui.unmount()
})

test('开了用量额度就能选，只提醒另扣；读不到套餐不乱标', async ($, on) => {
  const s = engine(on, { account: { ...PRO, oauthAccount: { organizationType: 'claude_pro', hasExtraUsageEnabled: true } } })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  const all = ((await ui.findAll({ type: 'Svg' })) as any[]).map(v => String(v.props?.source ?? '')).join('')
  expect(all.includes('另扣用量额度') && !all.includes('不建议选')).toBe(true)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(50)
  expect(picks(s)).toEqual([['set_session_model', 'claude-fable-5-2']])
  await ui.unmount()
})

test('读不到账号信息时，四个都照常', async ($, on) => {
  const s = engine(on, { account: null })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  expect(await has(ui, /不在/)).toBe(false)
  // 没有要说明的，就不多占一行
  expect(((await ui.findAll({ type: 'Text' })) as any[]).at(-1)?.text).toBe('最高')
  await ui.unmount()
})

const NOON = Date.parse('2026-12-26T12:00:00Z')
const HOUR = 3_600_000
const iso = (ms: number) => new Date(ms).toISOString()
/** 应用的用量表：5 小时的用了多少、什么时候恢复；这一周的 */
const table = (used: number, until: number | undefined, week = 13) => ({ plan: { status: 'ok', plan: 'Pro', windows: [{ label: '5-hour limit', percentUsed: used, ...(until === undefined ? {} : { resetsAt: iso(until) }) }, { label: 'Weekly · all models', percentUsed: week, resetsAt: iso(NOON + 149.5 * HOUR) }] }, context: {} })
const words = async (ui: any) => ((await ui.findAll({ type: 'Text' })) as any[]).map(v => v.text)

test('展开就写着套餐额度用了多少、多久恢复，时间跟着走', async ($, on) => {
  const s = engine(on, { now: NOON, usage: table(52, NOON + 3.31 * HOUR) })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(await has(ui, /已用/)).toBe(false)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  const said = await words(ui)
  expect(said.slice(said.indexOf('套餐额度'), said.indexOf('套餐额度') + 7)).toEqual(['套餐额度', '5 小时', '已用 52%', '3 小时 18 分后恢复', '本周', '已用 13%', '6 天 5 小时后恢复'])
  const lines = async () => ((await ui.findAll({ type: 'Svg' })) as any[]).map(v => String(v.props?.source ?? '')).filter(v => v.includes('viewBox="0 0 112 20"'))
  const drawn = await lines()
  expect(drawn.length === 2 && drawn.every(v => v.includes('#f3c069') && !v.includes('#f0a24a'))).toBe(true)
  await s.clock.advance(60_000)
  expect(await has(ui, /^3 小时 17 分后恢复$/)).toBe(true)
  // 数没变，那两条线就不重画
  expect(await lines()).toEqual(drawn)
  await ui.press({ key: 'effort-max' } as any)
  await s.clock.advance(50)
  expect(await lines()).toEqual(drawn)
  expect(s.asks.filter(([name]) => name !== 'set_session_model')).toEqual([['set_session_effort', 'max']])
  expect(picks(s)).toEqual([])
  await ui.unmount()
})

test('收着的时候，用到八成才在右边提醒；用完了照说，恢复了就收走', async ($, on) => {
  const s = engine(on, { now: NOON, usage: table(79, NOON + 48.5 * 60_000) })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  const art = async () => ((await ui.findAll({ type: 'Svg' })) as any[]).length
  expect((await has(ui, /额度/)) === false && (await art()) === 3).toBe(true)
  s.usage = table(82, NOON + 48.5 * 60_000)
  await s.clock.advance(5 * 60_000)
  expect(await has(ui, /^5 小时额度已用 82%，43 分钟后恢复$/)).toBe(true)
  expect(await art()).toBe(2)
  s.usage = table(100, NOON + 48.5 * 60_000)
  await s.clock.advance(3 * 60_000)
  // 展开时再读一次，不用等到点
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(2100)
  expect((await has(ui, /^用完了$/)) && (await has(ui, /^40 分钟后恢复$/))).toBe(true)
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(1050)
  expect(await has(ui, /^5 小时额度用完了，40 分钟后恢复$/)).toBe(true)
  s.usage = table(0, undefined)
  await s.clock.advance(42 * 60_000)
  expect(await has(ui, /额度/)).toBe(false)
  await ui.unmount()
})

test('说完一句，引擎报来的新数马上写上；比手上旧的不算', async ($, on) => {
  const until = NOON + 2 * HOUR
  const s = engine(on, { now: NOON, usage: table(83, until) })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  const hear = async (percentUsed: number, at: number, changed = ['context', 'rateLimits']) => {
    await $.session.measure({ context: { size: 200_000 }, rateLimits: [{ kind: 'five_hour', percentUsed, resetsAt: iso(at) }, { kind: 'spend_limit', percentUsed: 99 }], changed } as any)
    await s.clock.advance(1050)
  }
  await hear(86.4, until + 400)
  expect(await has(ui, /^5 小时额度已用 86%，/)).toBe(true)
  await hear(81, until)
  await hear(97, until - 5 * HOUR)
  await hear(99, until, ['context'])
  expect(await has(ui, /^5 小时额度已用 86%，/)).toBe(true)
  await hear(3, until + 5 * HOUR)
  expect(await has(ui, /额度/)).toBe(false)
  await ui.unmount()
})

test('这一周的快用完了，也提醒；只管某一家模型的，用着那一家才提', async ($, on) => {
  const sonnet = { label: 'Weekly · Sonnet', percentUsed: 99, resetsAt: iso(NOON + 50 * HOUR) }
  const usage = table(85, NOON + HOUR, 91)
  usage.plan.windows.push(sonnet)
  const s = engine(on, { now: NOON, usage })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(await has(ui, /^本周额度已用 91%，6 天 5 小时后恢复$/)).toBe(true)
  await $.command.run({ command: 'model', args: 'sonnet' } as any)
  await s.clock.advance(12_000)
  expect(await has(ui, /^本周 Sonnet额度已用 99%，2 天 1 小时后恢复$/)).toBe(true)
  await ui.unmount()
})

test('不按套餐算、读不到的，不多占一行；工具接得晚，接上了就有', async ($, on) => {
  const s = engine(on, { now: NOON, connects: 9000, usage: { plan: { status: 'not_applicable' }, context: {} } })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(20_000)
  expect(s.reads > 0 && !(await has(ui, /套餐额度/))).toBe(true)
  s.usage = { plan: { status: 'unavailable', plan: 'Pro' }, context: {} }
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(40_000)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(2100)
  expect(await has(ui, /套餐额度/)).toBe(false)
  s.usage = table(52, NOON + 3 * HOUR)
  await s.clock.advance(8000)
  expect(await has(ui, /^已用 52%$/)).toBe(true)
  await ui.unmount()
})

test('没有应用的用量表，就用引擎听来的；终端里写成一行字', async ($, on) => {
  const s = engine(on, { now: NOON, isBare: true, entry: 'cli', limits: [{ kind: 'five_hour', percentUsed: 52.5, resetsAt: iso(NOON + 3.31 * HOUR) }, { kind: 'seven_day', percentUsed: 96, resetsAt: iso(NOON + 149.5 * HOUR) }] })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'terminal' } as any)
  await $.command.run({ command: 'pick', args: '' } as any)
  await s.clock.advance(50)
  expect((await has(ui, /^5 小时已用 52%，3 小时 18 分后恢复$/)) && (await has(ui, /^本周已用 96%，6 天 5 小时后恢复$/))).toBe(true)
  await ui.unmount()
})

test('平时五分钟读一次，没人理就不读了，有人回来马上再读', async ($, on) => {
  const s = engine(on, { now: NOON, side: 4, beat: 0, usage: table(20, NOON + 3 * HOUR) })
  await $.session.start(START)
  await s.clock.advance(9 * 60_000)
  expect(s.reads).toBe(2)
  await s.clock.advance(60 * 60_000)
  const kept = s.reads
  expect(kept <= 4).toBe(true)
  await $.turn.start({ text: '你好', turnId: 't1' } as any)
  await s.clock.advance(1500)
  expect(s.reads).toBe(kept + 1)
})

/** 平常那一条在不在：她照着那几个金字找地方，演的时候一个字都不能动 */
const label = async (ui: any): Promise<string> => {
  const golds = ((await ui.findAll({ type: 'Text' })) as any[]).filter(v => v.props.bold && v.props.color === '#ffd98a')

  return golds.length === 1 && (await ui.findAll({ type: 'Svg' })).length >= 2 && !(await button(ui, 'haiku')) ? JSON.stringify(golds[0].props) : ''
}

test('桌宠在：点换一个，字留在原处，她拔出剑才展开；收起后马上换回平常那一条，剑再飞回来', async ($, on) => {
  const s = engine(on, { pet: { say: 'here' } })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  const calm = await label(ui)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(60)
  const call = s.calls[0]
  expect(calm !== '' && (await label(ui)) === calm).toBe(true)
  expect(call.act === 'pull' && call.w >= 300 && call.at === s.clock.now() - 60).toBe(true)
  s.pet = { id: call.id, say: 'coming' }
  await s.clock.advance(2000)
  expect(await label(ui)).toBe(calm)
  s.pet = { id: call.id, say: 'out' }
  await s.clock.advance(100)
  expect(await button(ui, 'haiku')).toBe(true)
  await ui.press({ key: 'sonnet' } as any)
  await s.clock.advance(50)
  expect(s.model).toBe('claude-sonnet-5-6')
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(60)
  const back = s.calls[1]
  expect(back.act === 'back' && back.id !== call.id && (await label(ui)) !== '').toBe(true)
  s.pet = { id: back.id, say: 'coming' }
  await s.clock.advance(900)
  expect(await label(ui)).not.toBe('')
  s.pet = { id: back.id, say: 'in' }
  await s.clock.advance(100)
  expect((await label(ui)) !== '' && (await has(ui, /^Sonnet 5\.6$/))).toBe(true)
  expect(s.calls.length).toBe(2)
  await ui.unmount()
})

test('桌宠没答应：半秒就直接展开，下回不白等；她又出来了再叫她', async ($, on) => {
  const s = engine(on, { pet: { say: 'here' } })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(300)
  expect(await button(ui, 'haiku')).toBe(false)
  await s.clock.advance(300)
  expect((await button(ui, 'haiku')) && s.pet.say === 'gone').toBe(true)
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(50)
  expect((await label(ui)) !== '' && s.calls.length === 1).toBe(true)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  expect((await button(ui, 'haiku')) && s.calls.length === 1).toBe(true)
  await ui.press({ key: 'fold' } as any)
  s.pet = { say: 'here' }
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  expect(s.calls.length).toBe(2)
  s.pet = { id: s.calls[1].id, say: 'no' }
  await s.clock.advance(60)
  expect(await button(ui, 'haiku')).toBe(true)
  await ui.unmount()
})

test('等不及又点一下：马上展开，剑拔出来了照样记着，收起时还回去', async ($, on) => {
  const s = engine(on, { pet: { say: 'here' } })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  s.pet = { id: s.calls[0].id, say: 'coming' }
  await s.clock.advance(300)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  expect(await button(ui, 'haiku')).toBe(true)
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(50)
  expect(await label(ui)).not.toBe('')
  s.pet = { id: s.calls[0].id, say: 'out' }
  await s.clock.advance(100)
  expect(s.calls.length === 2 && s.calls[1].act === 'back' && !(await button(ui, 'haiku'))).toBe(true)
  // 剑还在飞，又要换：不等
  s.pet = { id: s.calls[1].id, say: 'coming' }
  await s.clock.advance(100)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  expect(await button(ui, 'haiku')).toBe(true)
  s.pet = { id: s.calls[1].id, say: 'in' }
  await s.clock.advance(100)
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(50)
  expect((await label(ui)) !== '' && s.calls.length === 2).toBe(true)
  await ui.unmount()
})

test('她答应了却没了下文：最多等六秒，照样展开；不在桌面端就不叫她', async ($, on) => {
  const s = engine(on, { pet: { say: 'here' } })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await $.command.run({ command: 'pick', args: '' } as any)
  await s.clock.advance(50)
  s.pet = { id: s.calls[0].id, say: 'coming' }
  await s.clock.advance(5000)
  expect(await button(ui, 'haiku')).toBe(false)
  await s.clock.advance(1200)
  expect(await button(ui, 'haiku')).toBe(true)
  await ui.unmount()
})

test('应用没换成，说出原因，不假装换了', async ($, on) => {
  const s = engine(on, { refuses: `This session did not accept the switch to "claude-haiku-5-5" (Couldn't confirm model "claude-haiku-5-5" with the API, so the model was not changed.). get_session reports the model it has now.` })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'haiku' } as any)
  await s.clock.advance(50)
  const why = '没换成 Haiku：没连上服务器，过一会儿再点一次。'
  expect(s.toasts).toEqual([why])
  expect(await has(ui, new RegExp(why))).toBe(true)
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(50)
  expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  await ui.unmount()
})

test('会话正在跑时换：引擎点头之前写着正在换，点了头才弹图案', async ($, on) => {
  const s = engine(on, { late: 900 })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'sonnet' } as any)
  await s.clock.advance(100)
  const tags = async () => ((await ui.findAll({ type: 'Svg' })) as any[]).map(v => String(v.props?.source ?? '')).filter(v => v.includes('>Sonnet<')).join('')
  expect(s.app.model).toBe('claude-sonnet-5-6')
  expect((await tags()).includes('正在换…')).toBe(true)
  await s.clock.advance(1500)
  expect((await tags()).includes('正在用')).toBe(true)
  await s.clock.advance(4000)
  expect(await has(ui, /^Sonnet 5\.6$/)).toBe(true)
  expect(s.toasts).toEqual([])
  await ui.unmount()
})

test('会话正在跑时选了引擎不收的：不说换好了，说清楚为什么，还是原来那个', async ($, on) => {
  const s = engine(on, { late: 1200, denies: ['fable'] })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(300)
  expect(s.app.model).toBe('claude-fable-5-2')
  await s.clock.advance(2500)
  const why = '没换成：Fable 要先开用量额度，你的账号没开。'
  expect(s.toasts).toEqual([why])
  expect(await has(ui, new RegExp(why))).toBe(true)
  await ui.press({ key: 'fold' } as any)
  await s.clock.advance(3000)
  expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  expect(picks(s).length).toBe(1)
  await ui.unmount()
})

test('在应用的菜单里点了引擎不收的：菜单改回去之前，这边一直是原来那个', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(3000)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  s.app.model = 'claude-fable-5-2'
  for (let i = 0; i < 6; i += 1) {
    await s.clock.advance(500)
    expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  }
  s.app.model = 'claude-opus-5-6'
  await s.clock.advance(30_000)
  expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  expect(picks(s).length).toBe(0)
  await ui.unmount()
})

test('菜单写着一个、引擎用着另一个：这一条说实话，再把菜单拨过来', async ($, on) => {
  const s = engine(on, { app: { model: 'claude-sonnet-5-6', effort: 'high' } })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  for (let i = 0; i < 10; i += 1) {
    await s.clock.advance(1000)
    expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  }
  await s.clock.advance(20_000)
  expect(picks(s)).toEqual([['set_session_model', 'claude-opus-5-6']])
  expect(s.app.model).toBe('claude-opus-5-6')
  expect(s.model).toBe('claude-opus-5-6')
  await ui.unmount()
})

test('菜单以为已经在用了、引擎其实不是：点它就直接换引擎', async ($, on) => {
  const s = engine(on, { app: { model: 'claude-sonnet-5-6', effort: 'high' } })
  await $.session.start(START)
  await s.clock.advance(2500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'sonnet' } as any)
  await s.clock.advance(400)
  expect(s.runs.filter(r => Array.isArray(r))).toEqual([['model', 'claude-sonnet-5-6']])
  expect(s.model).toBe('claude-sonnet-5-6')
  await s.clock.advance(4000)
  expect(await has(ui, /^Sonnet 5\.6$/)).toBe(true)
  await ui.unmount()
})

test('干活时引擎自己换了一下又换回来：不弹，也不去拨菜单', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(3000)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await $.turn.start({ text: '/查一下', turnId: 't1' } as any)
  s.model = 'claude-haiku-5-5'
  await s.clock.advance(30_000)
  expect(await has(ui, /俳句/)).toBe(false)
  s.model = 'claude-opus-5-6'
  await $.turn.complete({ answer: '好', durationMs: 1, isAborted: false, turnId: 't1', reason: 'answer' } as any)
  await s.clock.advance(5000)
  expect(picks(s).length).toBe(0)
  expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  await ui.unmount()
})

test('用着旧一版的，就写旧一版的号', async ($, on) => {
  const s = engine(on, { model: 'claude-opus-4-8', app: { model: 'claude-opus-4-8', effort: 'high' } })
  await $.session.start(START)
  await s.clock.advance(3000)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(await has(ui, /^Opus 4\.8$/)).toBe(true)
  await ui.unmount()
})

test('没有应用的工具时，退回到 /model 和 /effort', async ($, on) => {
  const s = engine(on, { isBare: true })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'effort-low' } as any)
  await ui.press({ key: 'haiku' } as any)
  await s.clock.advance(50)
  expect(s.runs.filter(r => Array.isArray(r))).toEqual([['effort', 'low'], ['model', 'haiku']])
  await ui.unmount()
})

test('开屏里选的模型带进第一个会话，只用一次', async ($, on) => {
  const s = engine(on, { now: 2_000_000, pick: JSON.stringify({ model: 'haiku', at: 1_990_000 }) })
  await $.session.start(START)
  await s.clock.advance(2000)
  expect(picks(s)).toEqual([['set_session_model', 'claude-haiku-5-5']])
  await $.session.start(START)
  await s.clock.advance(2000)
  expect(picks(s).length).toBe(1)
})

test('刚打开时应用的工具还没接上：开屏里选的等它接上再换，菜单和引擎一起变', async ($, on) => {
  const s = engine(on, { now: 2_000_000, connects: 6000, pick: JSON.stringify({ model: 'haiku', at: 1_990_000 }) })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await s.clock.advance(2000)
  expect(await has(ui, /正在换到 Haiku/)).toBe(true)
  expect(s.model).toBe('claude-opus-5-6')
  // 紧接着就发了第一句话：在干活也照样换
  await $.turn.start({ text: '你好', turnId: 't1' } as any)
  await s.clock.advance(6000)
  expect([s.model, s.app.model]).toEqual(['claude-haiku-5-5', 'claude-haiku-5-5'])
  await s.clock.advance(20_000)
  expect(await has(ui, /^Haiku 5\.5$/)).toBe(true)
  expect(picks(s).length).toBe(1)
  expect(s.runs.filter(r => Array.isArray(r))).toEqual([])
  await ui.unmount()
})

test('应用的工具一直接不上：二十秒后只换引擎，套餐外的不换', async ($, on) => {
  const s = engine(on, { now: 2_000_000, isBare: true, pick: JSON.stringify({ model: 'haiku', at: 1_990_000 }) })
  await $.session.start(START)
  await s.clock.advance(15_000)
  expect(s.runs.filter(r => Array.isArray(r))).toEqual([])
  await s.clock.advance(10_000)
  expect(s.runs.filter(r => Array.isArray(r))).toEqual([['model', 'haiku']])
  expect(s.model).toBe('claude-haiku-5-5')
  expect(s.toasts).toEqual([])
  // 弹出来的那张图案先收回去
  await s.clock.advance(10_000)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'fable' } as any)
  await s.clock.advance(3000)
  expect(s.runs.filter(r => Array.isArray(r)).length).toBe(1)
  expect(s.toasts).toEqual(['没换成：Fable 要先开用量额度，你的账号没开。'])
  await ui.unmount()
})

test('还没换好又点了别的：听最后一次的', async ($, on) => {
  const s = engine(on, { late: 1500 })
  await $.session.start(START)
  await s.clock.advance(1500)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'sonnet' } as any)
  await s.clock.advance(400)
  await ui.press({ key: 'haiku' } as any)
  await s.clock.advance(9000)
  expect([s.model, s.app.model]).toEqual(['claude-haiku-5-5', 'claude-haiku-5-5'])
  expect(await has(ui, /^Haiku 5\.5$/)).toBe(true)
  expect(s.toasts).toEqual([])
  await ui.unmount()
})

test('自己输 /model 换到套餐外的：说清楚会失败，不去反复拨应用的菜单', async ($, on) => {
  const s = engine(on, { denies: ['fable'] })
  await $.session.start(START)
  await s.clock.advance(3000)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await $.command.run({ command: 'model', args: 'fable' } as any)
  await s.clock.advance(4000)
  expect(await has(ui, /你的账号也没开用量额度，发出去的话会失败/)).toBe(true)
  await s.clock.advance(60_000)
  expect(picks(s).length).toBe(0)
  await ui.unmount()
})

test('开屏里选了引擎不收的：说清楚，不假装换了', async ($, on) => {
  const s = engine(on, { now: 2_000_000, connects: 6000, denies: ['fable'], pick: JSON.stringify({ model: 'fable', at: 1_990_000, sure: true }) })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await s.clock.advance(8000)
  expect(s.toasts).toEqual(['没换成：Fable 要先开用量额度，你的账号没开。'])
  await s.clock.advance(10_000)
  expect(await has(ui, /^Opus 5\.6$/)).toBe(true)
  expect(picks(s).length).toBe(1)
  expect([s.model, s.app.model]).toEqual(['claude-opus-5-6', 'claude-opus-5-6'])
  await ui.unmount()
})

test('隔太久的不动模型', async ($, on) => {
  const old = engine(on, { now: 9_000_000, pick: JSON.stringify({ model: 'haiku', at: 1_000 }) })
  await $.session.start(START)
  await old.clock.advance(2000)
  expect(picks(old).length).toBe(0)
})

test('开屏里选了套餐没有的：没确认过先问', async ($, on) => {
  const s = engine(on, { now: 2_000_000, pick: JSON.stringify({ model: 'fable', at: 1_990_000 }) })
  await $.session.start(START)
  await s.clock.advance(2000)
  expect(picks(s).length).toBe(0)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  expect(await has(ui, /换过去会被拒绝；刚开好的话，再点它一次试试/)).toBe(true)
  await ui.unmount()
})

test('开屏里确认过的照换', async ($, on) => {
  const s = engine(on, { now: 2_000_000, pick: JSON.stringify({ model: 'fable', at: 1_990_000, sure: true }) })
  await $.session.start(START)
  await s.clock.advance(2000)
  expect(picks(s)).toEqual([['set_session_model', 'claude-fable-5-2']])
})

test('/face 能调亮、调暗、关掉、再打开，记得住；侧栏那一条也收到', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  await s.clock.advance(1500)
  const run = (args: string) => $.command.run({ command: 'face', args } as any)
  await run('亮')
  expect(JSON.parse(s.writes['sunflower-theme.json'] ?? '{}')).toEqual({ veil: 0.7, gain: 1.4 })
  await run('暗')
  await run('暗')
  expect(s.themes.at(-1).backdrop.glass.opacity).toBe(0.8)
  await run('off')
  expect(s.themes.at(-1)).toBe(null)
  expect(JSON.parse(s.writes['sunflower-theme.json'] ?? '{}')).toEqual({ off: true })
  const count = s.themes.length
  await $.session.start(START)
  expect(s.themes.length).toBe(count)
  await run('on')
  expect(s.themes.at(-1).backdrop.glass.opacity).toBe(0.8)
  expect(JSON.parse(s.writes['sunflower-theme.json'] ?? '{}')).toEqual({ veil: 0.8, gain: 1 })
  expect(s.store.get('level')).toBe(1)
  expect((await run('随便')).text).toMatch(/可以写/)
})

test('/pick off 收起那一条，/pick 还能展开；/startup 只重播', async ($, on) => {
  const s = engine(on)
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await $.command.run({ command: 'pick', args: 'off' } as any)
  await s.clock.advance(50)
  expect((await ui.find({ type: 'Button' } as any)) == null).toBe(true)
  await $.command.run({ command: 'pick', args: '' } as any)
  await s.clock.advance(50)
  expect(await button(ui, 'opus')).toBe(true)
  await $.command.run({ command: 'startup', args: '' } as any)
  expect(s.runs.at(-1)).toBe('/now')
  await ui.unmount()
})

const NAMED = { title: '画一张图', model: 'claude-opus-5-6', effort: 'high' }
/** 看着背景过一段时间，数它换了几回 */
const watch = async (s: Seen, ui: any, ms: number): Promise<number> => {
  let changes = 0
  let last = await sourceOf(ui)
  for (let t = 0; t < ms; t += 100) {
    await s.clock.advance(100)
    const now = await sourceOf(ui)
    if (now !== last) changes += 1
    last = now
  }

  return changes
}
const ask = ($: any, turnId: string, more: object = {}) => $.turn.start({ text: '你好', turnId, ...more } as any)
const answer = ($: any, turnId: string, isAborted = false, more: object = {}) => $.turn.complete({ answer: '好', durationMs: 1, isAborted, turnId, reason: isAborted ? 'aborted' : 'answer', ...more } as any)

test('动作有人放：背景一直是那张静止的画，问、答、发呆都不换', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  await s.clock.advance(3000)
  const rest = await sourceOf(ui)
  expect(isAwake(rest) && rest.includes('translate(0 0)') && !rest.includes('stroke="#ffd98a"')).toBe(true)
  expect(await watch(s, ui, 15_000)).toBe(0)
  await ask($, 't1')
  expect(await watch(s, ui, 8000)).toBe(0)
  await answer($, 't1')
  expect(await watch(s, ui, 8000)).toBe(0)
  expect(await sourceOf(ui)).toBe(rest)
  expect(s.store.get('hosted')).toBe(true)
  await ui.unmount()
})

test('刚发生了什么，按先后写给那一份：进来、在写、写完、被打断', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  expect(s.acts.length).toBe(0)
  await s.clock.advance(1500)
  expect(s.acts.map(a => [a.title, a.act])).toEqual([['画一张图', 'rest']])
  await ask($, 't1')
  await answer($, 't1')
  await s.clock.advance(100)
  s.app.title = '画两张图'
  await s.clock.advance(2100)
  await ask($, 't2')
  await s.clock.advance(100)
  await answer($, 't2', true)
  await ask($, 't3', { agentId: 'a1' })
  await answer($, 't3', false, { agentId: 'a1' })
  await s.clock.advance(100)
  expect(s.acts.map(a => [a.title, a.act])).toEqual([['画一张图', 'rest'], ['画一张图', 'work'], ['画一张图', 'done'], ['画两张图', 'rest'], ['画两张图', 'work'], ['画两张图', 'rest']])
  expect(s.acts.every((a, i) => typeof a.at === 'number' && a.at >= (s.acts[i - 1]?.at ?? 0))).toBe(true)
})

test('说到一半才起名字：用新名字再报一遍在写', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  await s.clock.advance(1500)
  await ask($, 't1')
  await s.clock.advance(100)
  s.app.title = '起好了名字'
  await s.clock.advance(2100)
  expect(s.acts.slice(-2).map(a => [a.title, a.act])).toEqual([['画一张图', 'work'], ['起好了名字', 'work']])
})

test('一进来就在写的，定下来时写的是在写；没有会话工具就不写名字', async ($, on) => {
  const s = engine(on, { side: 0, isBare: true })
  await $.session.start(START)
  await ask($, 't1')
  await s.clock.advance(1500)
  expect(s.acts.map(a => a.act)).toEqual(['work'])
  expect('title' in s.acts[0]).toBe(false)
})

test('动作有人放：换模型背景只换一回，图案直接是画完的', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  const back = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  const band = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await s.clock.advance(3000)
  const before = await sourceOf(back)
  s.app = { ...NAMED, model: 'claude-sonnet-5-6' }
  s.model = 'claude-sonnet-5-6'
  expect(await watch(s, back, 14_000)).toBe(1)
  const now = await sourceOf(back)
  expect(now !== before && now.includes('translate(0 0)') && !now.includes('stroke-dashoffset')).toBe(true)
  expect(s.acts.map(a => a.act)).toEqual(['rest', 'mark'])
  expect(await has(band, /^Sonnet 5\.6$/)).toBe(true)
  await band.unmount()
  await back.unmount()
})

test('动作有人放：十分钟没人理，流光照样停；再问又回来', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  const band = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await s.clock.advance(3000)
  const count = async () => ((await band.findAll({ type: 'Svg' })) as any[]).length
  expect(await count()).toBe(3)
  await s.clock.advance(9 * 60_000)
  expect(await count()).toBe(3)
  await s.clock.advance(2 * 60_000)
  expect(await count()).toBe(2)
  await ask($, 't1')
  await s.clock.advance(100)
  expect(await count()).toBe(3)
  await band.unmount()
})

for (const side of [3, 'none'] as const) {
  test(side === 3 ? '那一份说有显卡用不着它：不写给它，照旧自己来' : '那一份叫不起来：照旧一格一格递', async ($, on) => {
    const s = engine(on, { side, app: { ...NAMED } })
    s.store.set('hosted', true)
    await $.session.start(START)
    const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
    await s.clock.advance(1500)
    expect(s.store.get('hosted')).toBe(false)
    expect(await watch(s, ui, 14_000) >= 2).toBe(true)
    await ask($, 't1')
    await s.clock.advance(500)
    expect((await sourceOf(ui)).includes('translate(3 3)')).toBe(true)
    await answer($, 't1')
    await s.clock.advance(500)
    expect(s.acts.length).toBe(0)
    await ui.unmount()
  })
}

test('上次就是它放的：这次从第一格起就不自己动', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  s.store.set('hosted', true)
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  expect(await watch(s, ui, 8000)).toBe(0)
  await ui.unmount()
})

test('/face off 以后不再写给它；/face on 再叫一次', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  await s.clock.advance(1500)
  await $.command.run({ command: 'face', args: 'off' } as any)
  await ask($, 't1')
  await answer($, 't1')
  await s.clock.advance(3000)
  expect(s.acts.map(a => a.act)).toEqual(['rest'])
  expect(s.runs).toEqual(['/side'])
  await $.command.run({ command: 'face', args: 'on' } as any)
  await s.clock.advance(100)
  expect(s.runs).toEqual(['/side', '/side'])
  expect(s.acts.map(a => a.act)).toEqual(['rest', 'rest'])
  await $.command.run({ command: 'face', args: '亮' } as any)
  expect(s.runs.length).toBe(2)
})

// 新版的那一份连画也管：它画的是原画，插件这边只铺底色
const isGround = (source: string) => source.includes('fill="#0b0c15"') && source.length < 8000 && !isAwake(source)

test('整张脸有人画：背景只铺一片底色，右边的图案还在；问、答都不换，照样告诉它', async ($, on) => {
  const s = engine(on, { side: 4, beat: 5000, app: { ...NAMED } })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  expect(isAwake(await sourceOf(ui))).toBe(true)
  await s.clock.advance(1500)
  const now = await sourceOf(ui)
  expect(isGround(now) && now.includes('<path')).toBe(true)
  expect([s.store.get('plain'), s.store.get('hosted')]).toEqual([true, true])
  await ask($, 't1')
  await s.clock.advance(3000)
  await answer($, 't1')
  expect(await watch(s, ui, 30_000)).toBe(0)
  expect(s.acts.map(a => a.act)).toEqual(['rest', 'work', 'done'])
  expect(s.runs).toEqual(['/side'])
  await ui.unmount()
})

test('上次就是它画的：从第一格起就只铺底色，换模型只换图案', async ($, on) => {
  const s = engine(on, { side: 4, beat: 5000, app: { ...NAMED }, store: new Map([['plain', true], ['hosted', true]]) })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  const first = await sourceOf(ui)
  expect(isGround(first)).toBe(true)
  await s.clock.advance(3000)
  s.app = { ...NAMED, model: 'claude-sonnet-5-6' }
  s.model = 'claude-sonnet-5-6'
  expect(await watch(s, ui, 14_000)).toBe(1)
  const now = await sourceOf(ui)
  expect(isGround(now) && now !== first).toBe(true)
  await ui.unmount()
})

test('应用自己用显卡：整张脸还是它画，照样告诉它', async ($, on) => {
  const s = engine(on, { side: 4, beat: 5000, hasCard: true, app: { ...NAMED } })
  await $.session.start(START)
  await s.clock.advance(1500)
  await ask($, 't1')
  await answer($, 't1')
  await s.clock.advance(100)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  expect(isGround(await sourceOf(ui))).toBe(true)
  expect(s.acts.map(a => a.act)).toEqual(['rest', 'work', 'done'])
  await ui.unmount()
})

test('它没了音讯就再叫一次；叫得来照旧，叫不来就换回自己这张画', async ($, on) => {
  const s = engine(on, { side: 4, beat: 5000, app: { ...NAMED } })
  await $.session.start(START)
  const ui = await $.ui.mount({ ...BACK, surface: 'desktop' } as any)
  await s.clock.advance(60_000)
  expect(s.runs).toEqual(['/side'])
  s.beat = 200_000
  await s.clock.advance(17_000)
  expect(s.runs.length).toBe(2)
  expect(isGround(await sourceOf(ui))).toBe(true)
  s.side = 'none'
  await s.clock.advance(17_000)
  expect(s.runs.length).toBe(2)
  await s.clock.advance(50_000)
  expect(isAwake(await sourceOf(ui))).toBe(true)
  expect(s.store.get('plain')).toBe(false)
  const tried = s.runs.length
  await s.clock.advance(60_000)
  expect(s.runs.length).toBe(tried)
  await ui.unmount()
})

test('写不进去也不耽误别的', async ($, on) => {
  const s = engine(on, { side: 0, isFull: true, app: { ...NAMED } })
  await $.session.start(START)
  await s.clock.advance(1500)
  await ask($, 't1')
  await answer($, 't1')
  const ui = await $.ui.mount({ ...BAND, surface: 'desktop' } as any)
  await ui.press({ key: 'pick' } as any)
  await s.clock.advance(50)
  await ui.press({ key: 'sonnet' } as any)
  await s.clock.advance(50)
  expect(s.app.model).toBe('claude-sonnet-5-6')
  expect(s.toasts.length).toBe(0)
  await ui.unmount()
})

test('有显卡：不写给那一份', async ($, on) => {
  const s = engine(on, { side: 3, hasCard: true, app: { ...NAMED } })
  await $.session.start(START)
  await s.clock.advance(1500)
  await ask($, 't1')
  await answer($, 't1')
  await s.clock.advance(100)
  expect(s.acts.length).toBe(0)
})

test('主题到之前先打个招呼，好让整张脸让开；关掉了就不打', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED } })
  await $.session.start(START)
  await s.clock.advance(1500)
  expect(s.dawns.length).toBe(1)
  expect(s.themes.length).toBeGreaterThan(0)
})

test('/face off 过的：打开时不打招呼', async ($, on) => {
  const s = engine(on, { side: 0, app: { ...NAMED }, store: new Map([['level', -3]]) })
  await $.session.start(START)
  await s.clock.advance(1500)
  expect(s.dawns.length).toBe(0)
})

test('记给桌宠看：在写、写完、被打断、等人点头；分身的不算，脸关着也照记', async ($, on) => {
  const s = engine(on, { side: 3, app: { ...NAMED }, store: new Map([['level', -3]]) })
  on('classic.PermissionRequest', () => ({}))
  await $.session.start(START)
  await s.clock.advance(2500)
  await ask($, 't1')
  await $.classic.PermissionRequest({ tool_name: 'Bash', tool_input: {} } as any)
  await answer($, 't1')
  await ask($, 't2')
  await answer($, 't2', true)
  await ask($, 't3', { agentId: 'a1' })
  await answer($, 't3', false, { agentId: 'a1' })
  await s.clock.advance(100)
  expect(s.acts.length).toBe(0)
  expect(s.news.map(a => [a.id, a.title, a.act])).toEqual([['one', '画一张图', 'work'], ['one', '画一张图', 'ask'], ['one', '画一张图', 'done'], ['one', '画一张图', 'work'], ['one', '画一张图', 'rest']])
})

test('不在桌面端就不记；/pet 叫她出来，/pet off 收起来', async ($, on) => {
  const s = engine(on, { entry: 'cli', app: { ...NAMED } })
  await $.session.start(START)
  await ask($, 't1')
  await s.clock.advance(100)
  expect(s.news.length).toBe(0)
  s.runs.length = 0
  const out = await $.command.run({ command: 'pet', args: '' } as any)
  expect(String((out as any).text)).toMatch(/任务栏/)
  await $.command.run({ command: 'pet', args: 'off' } as any)
  expect(s.runs).toEqual(['/pet', 'off'])
})

test('/startup utc+9 只改时区，不重播；写错了说怎么写', async ($, on) => {
  const s = engine(on, { app: { ...NAMED } })
  await $.session.start(START)
  s.runs.length = 0
  for (const [said, kept] of [['utc+9', 9], ['UTC-5', -5], ['+5:30', 5.5], ['8', 8], ['utc−3', -3]] as const) {
    await $.command.run({ command: 'startup', args: said } as any)
    expect(JSON.parse(s.writes['sunflower-clock.json'] ?? '{}').utc).toBe(kept)
  }
  const out = await $.command.run({ command: 'startup', args: 'utc+20' } as any)
  expect(String((out as any).text)).toMatch(/这样写/)
  expect(JSON.parse(s.writes['sunflower-clock.json'] ?? '{}').utc).toBe(-3)
  expect(s.runs.length).toBe(0)
  await $.command.run({ command: 'startup', args: '' } as any)
  expect(s.runs).toEqual(['/now'])
})
