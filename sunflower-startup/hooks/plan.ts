import type { EngineInterface } from 'claude-code'

import { MODELS } from './scene'

/** 套餐：名字；哪些模型不含在里面、要扣用量额度；额度开了没有 */
export type Plan = { name: string; extra: readonly string[]; hasCredits: boolean }

type Saved = {
  oauthAccount?: { organizationType?: unknown; hasExtraUsageEnabled?: unknown } | null
  clientDataCacheSlots?: Record<string, { data?: { cedar_lagoon?: Record<string, unknown> | null } | null } | null> | null
}

const NAMES: Record<string, string> = { free: 'Free', pro: 'Pro', max: 'Max', team: 'Team', enterprise: 'Enterprise' }

/**
 * 从 Claude Code 自己存的账号信息里看套餐。只取套餐名、额度开没开、哪些模型算额度这三样，
 * 不记录、不外传。读不到（比如用密钥登录）就当不知道，不乱标
 */
export async function readPlan($: EngineInterface): Promise<Plan | undefined> {
  const home = (await $.env.get('USERPROFILE')) ?? (await $.env.get('HOME'))
  if (home === undefined) return undefined
  const saved = JSON.parse(String(await $.fs.read(`${home}/.claude.json`))) as Saved
  const type = saved.oauthAccount?.organizationType
  if (typeof type !== 'string') return undefined
  const kind = type.replace(/^claude_/, '')
  const flags = Object.values(saved.clientDataCacheSlots ?? {}).map(s => s?.data?.cedar_lagoon).find(f => f !== undefined && f !== null)
  const extra = flags !== undefined && flags !== null
    ? MODELS.filter(m => flags[`claude-${m.id}`] === true).map(m => m.id)
    : kind === 'pro' || kind === 'free' ? ['fable'] : []

  return { name: NAMES[kind] ?? kind, extra, hasCredits: saved.oauthAccount?.hasExtraUsageEnabled === true }
}

/** no：套餐里没有，额度也没开；paid：能用，另扣额度；ok：随便用 */
export const standing = (plan: Plan | undefined, id: string): 'ok' | 'paid' | 'no' =>
  plan === undefined || !plan.extra.includes(id) ? 'ok' : plan.hasCredits ? 'paid' : 'no'
