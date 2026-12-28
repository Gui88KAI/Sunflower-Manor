import type { EngineInterface } from 'claude-code'

import { fromApp, fromEngine } from './quota'
import type { Quota } from './quota'

/** 桌面端自己记着的：这个会话叫什么、用哪个模型、多大的思考强度。右下角的菜单显示的就是它 */
export type AppState = { title: string | undefined; model: string | undefined; effort: string | undefined }
type Said = { text: string; isError: boolean }

/** 找桌面端办一件事，走它自己的会话工具，和点右下角的菜单是同一条路；不在桌面端就没有这些工具，回 undefined */
async function ask($: EngineInterface, name: string, input: Record<string, string>): Promise<Said | undefined> {
  try {
    const said = (await $.tool.call({ tool: `mcp__ccd_session_mgmt__${name}`, session_id: 'self', ...input } as never)) as { deny?: string; text?: string; isError?: boolean }

    return { text: said.deny ?? said.text ?? '', isError: said.deny !== undefined || said.isError === true }
  } catch {
    return undefined
  }
}

export async function readApp($: EngineInterface): Promise<AppState | undefined> {
  const said = await ask($, 'get_session', {})
  if (said === undefined || said.isError) return undefined
  try {
    const now = JSON.parse(said.text) as Record<string, unknown>
    const text = (key: string) => (typeof now[key] === 'string' && now[key] !== '' ? now[key] : undefined)

    return { title: text('title'), model: text('model'), effort: text('effort') }
  } catch {
    return undefined
  }
}

/**
 * 套餐额度用到哪儿了，和应用里那张用量表是同一份，读它不花额度。
 * 不在桌面端，就用引擎上一次说话时顺便听来的；都还没有，回 undefined
 */
export async function readQuota($: EngineInterface): Promise<Quota[] | undefined> {
  const said = await ask($, 'get_usage', {})
  const told = said === undefined || said.isError ? undefined : fromApp(said.text)
  if (told !== undefined) return told
  const heard = fromEngine((await $.session.usage()).rateLimits)

  return heard.length > 0 ? heard : undefined
}

/** 菜单里每一家最新的那个，比如 opus → claude-opus-5-6。报一个不存在的名字，它不会换，只会回说有哪些 */
export async function readModels($: EngineInterface): Promise<Record<string, string>> {
  const said = await ask($, 'set_session_model', { model: '?' })
  const best: Record<string, [number, string]> = {}
  for (const [id, family = '', major = '0', minor = '0'] of (said?.text ?? '').matchAll(/claude-(haiku|sonnet|opus|fable)-(\d+)-(\d{1,2})(?!\d)/g)) {
    const rank = Number(major) * 100 + Number(minor)
    if (rank > (best[family]?.[0] ?? 0)) best[family] = [rank, id]
  }

  return Object.fromEntries(Object.entries(best).map(([family, [, id]]) => [family, id]))
}

/** 只把应用的菜单拨过去：引擎已经在用它了 */
export async function moveMenu($: EngineInterface, id: string): Promise<void> {
  await ask($, 'set_session_model', { model: id })
}

// 会话正在跑时，应用先记下、先答应，引擎还要问过服务器才回话，一般一两秒，网慢就久一点
const WAITS = [0, 300, 500, 700, 1000, 1000, 1500, 2000, 2000, 3000, 3000]

/**
 * 换模型，等引擎真的换了才算换了。应用答应了不算数：它先改自己的菜单，引擎不收，过一会儿再改回去。
 * 应用没有工具，或者它以为已经在用这个、其实引擎不是，就用 /model 直接换引擎。
 * /model 不问服务器就换，所以 isOutside（套餐里没有、额度也没开）的不走它：换过去了，下一句话就失败
 */
export async function setModel($: EngineInterface, family: string, id: string | undefined, isOutside: boolean): Promise<Said> {
  const is = (name: string | undefined) => name !== undefined && name.toLowerCase().includes(family)
  const menu = (await readApp($))?.model
  const asked = id === undefined || is(menu) ? undefined : await ask($, 'set_session_model', { model: id })
  if (asked?.isError === true) return asked
  if (asked === undefined && isOutside) return { text: '', isError: true }
  const typed = asked === undefined ? await $.command.run({ command: 'model', args: is(menu) ? String(menu) : family }) : undefined
  for (const ms of WAITS) {
    if (ms > 0) await $.clock.sleep(ms)
    if (is(await $.session.model())) return { text: '', isError: false }
    // 应用的菜单又改回去了：被拒绝了。为什么，应用自己会弹一句，这里拿不到
    const now = asked !== undefined && ms > 0 ? (await readApp($))?.model : undefined
    if (now !== undefined && !is(now)) return { text: '', isError: true }
    // /model 说不行，或者说行、过了两三秒还没变，就是没换成
    if (typed !== undefined && (ms >= 1000 || !/^set model/i.test(typed.text ?? ''))) return { text: /^set model/i.test(typed.text ?? '') ? '' : typed.text ?? '', isError: true }
  }

  return { text: '', isError: true }
}

/** 应用和引擎回的是英文，说成一句听得懂的。isOutside：套餐里没有、额度也没开 */
export function reason(text: string, name: string, isOutside: boolean): string {
  if (/credits/i.test(text) || (text === '' && isOutside)) return `没换成：${name} 要先开用量额度，你的账号没开。`
  if (/confirm model|network error|connection|econn|timed? ?out|unreachable/i.test(text)) return `没换成 ${name}：没连上服务器，过一会儿再点一次。`
  if (/model list|in a moment|earlier switch|pending|busy/i.test(text)) return `没换成 ${name}：应用还没准备好，过几秒再点一次。`
  if (/\b429\b|rate.?limit/i.test(text)) return `没换成 ${name}：额度用完了，或者请求太密，过一会儿再点。`
  if (/available|included in your plan|restrict|recognized|not_found|\b40[34]\b/i.test(text)) return `没换成：你的账号现在用不了 ${name}。`

  return text === '' ? `没换成 ${name}，还是原来的。` : `没换成 ${name}：${text}`
}

export async function setEffort($: EngineInterface, level: string): Promise<Said> {
  const said = await ask($, 'set_session_effort', { effort: level })
  if (said !== undefined) return said
  const { text } = await $.command.run({ command: 'effort', args: level })

  return { text: text ?? '', isError: false }
}
