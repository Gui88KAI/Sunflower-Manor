import type { EngineInterface } from 'claude-code'

// 石中剑：换模型的时候，「Opus 5.6 … 换一个」那几个字正上方长出一堆石头，桌宠跳过来把剑拔走，画面才展开；收起时剑自己飞回去。
// 石头、剑、她，都是 sunflower.exe 画的（Sword.cs）；这里只叫她、等她回话。她照着那几个金字找地方，所以这一会儿字要留在原处

/** 剑在哪儿：in 在石头里；called 叫了她，还没拔出来；out 在她那儿；back 正在飞回去 */
export type Blade = 'in' | 'called' | 'out' | 'back'

/** 她在的话几十毫秒就答应；答应了，拔剑、飞回去各要两三秒 */
const HELLO_MS = 500
const PULL_MS = 6000
const BACK_MS = 4500

const inFile = (home: string) => `${home}/.claude/sunflower-sword.json`
const outFile = (home: string) => `${home}/.claude/sunflower-sword-pet.json`

type Said = { id?: string; say?: string }
async function listen($: EngineInterface, home: string): Promise<Said> {
  try {
    return JSON.parse(String(await $.fs.read(outFile(home)))) as Said
  } catch {
    // 还没写过，或者正在写
    return {}
  }
}

/**
 * 叫她来拔剑（pull），或者叫剑回去（back）。办好了回 true；她不在、来不了、等太久，回 false
 */
export async function beckon($: EngineInterface, act: 'pull' | 'back', width: number): Promise<boolean> {
  const [home, entry, at, session] = await Promise.all([$.env.get('USERPROFILE'), $.env.get('CLAUDE_CODE_ENTRYPOINT'), $.clock.now(), $.session.id().catch(() => '')])
  if (home === undefined || entry !== 'claude-desktop' || (await listen($, home)).say === 'gone') return false
  const id = `${session}-${at}`
  await $.fs.write(inFile(home), JSON.stringify({ act, id, w: width, at }))
  let isComing = false
  for (;;) {
    await $.clock.sleep(40)
    const said = await listen($, home)
    if (said.id === id && said.say !== 'coming') return said.say === (act === 'pull' ? 'out' : 'in')
    isComing ||= said.id === id
    const waited = (await $.clock.now()) - at
    if (isComing ? waited > (act === 'pull' ? PULL_MS : BACK_MS) : waited > HELLO_MS) {
      // 没人答应：记下来，下回不白等。她一出来会自己改掉
      if (!isComing) await $.fs.write(outFile(home), JSON.stringify({ say: 'gone' }))

      return false
    }
  }
}
