import type { EngineInterface, Register } from 'claude-code'

const seen: string[] = []
let last = ''

async function save($: EngineInterface, line: string): Promise<void> {
  seen.push(`${await $.clock.now()}\t${line}`)
  await $.fs.write(`${await $.env.get('SWTEST_DIR')}/seen.log`, seen.join('\n'))
}

async function look($: EngineInterface): Promise<void> {
  const name = await $.session.model()
  if (name === last) return
  last = name
  await save($, `engine ${name}`)
}

export const register: Register = on => {
  on('ui.toast', async ($, e, next) => {
    await save($, `toast ${e.text}`)
    return next(e)
  })
  on('command.run', { command: 'model' }, async ($, e, next) => {
    const said = await next(e)
    await save($, `/model ${e.args} -> ${said.text}`)
    return said
  })
  on('session.start', async ($, e, next) => {
    await look($)
    $.clock.every(200, () => void look($).catch(() => undefined))
    return next(e)
  })
}
