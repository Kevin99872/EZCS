// 瀏覽器版的小判題器：在 Web Worker 裡執行，逐筆回報輸出，逾時就中止

export type Outcome = { ok: boolean; actual: string; error?: 'timeout' }

const TIME_LIMIT = 2000

const workerSource = `
onmessage = (event) => {
  const lines = []
  const show = (v) => typeof v === 'string' ? v : Object.is(v, -0) ? '-0' : typeof v === 'object' && v !== null ? JSON.stringify(v) : String(v)
  const console = { log: (...args) => { if (lines.length < 200) lines.push(args.map(show).join(' ')) } }
  try {
    new Function('input', 'console', event.data.code)(event.data.input, console)
    postMessage(lines.join('\\n'))
  } catch (error) {
    postMessage([...lines, String(error)].join('\\n'))
  }
}`

/** 與桌面版 CodeJudgeService.NormalizeOutput 相同：每行去頭尾空白、連續空白視為一個、忽略結尾空行 */
export function normalize(output: string) {
  return output
    .replace(/\r\n?/g, '\n')
    .split('\n')
    .map((line) => line.trim().replace(/\s+/g, ' '))
    .join('\n')
    .replace(/\n+$/, '')
}

function run(url: string, code: string, input: string) {
  return new Promise<{ actual: string; error?: 'timeout' }>((resolve) => {
    const worker = new Worker(url)
    const finish = (result: { actual: string; error?: 'timeout' }) => {
      clearTimeout(timer)
      worker.terminate()
      resolve(result)
    }
    const timer = setTimeout(() => finish({ actual: '', error: 'timeout' }), TIME_LIMIT)
    worker.onmessage = (event) => finish({ actual: String(event.data) })
    worker.onerror = (event) => finish({ actual: event.message })
    worker.postMessage({ code, input })
  })
}

/** 每筆測資都用新的 Worker，前一筆留下的狀態不會影響下一筆 */
export async function judge(
  code: string,
  cases: { input: string; expected: string }[],
  onCase: (index: number, outcome: Outcome) => void | Promise<void>,
) {
  const url = URL.createObjectURL(new Blob([workerSource], { type: 'text/javascript' }))
  try {
    for (const [index, test] of cases.entries()) {
      const result = await run(url, code, test.input)
      await onCase(index, { ...result, ok: !result.error && normalize(result.actual) === normalize(test.expected) })
      // 無窮迴圈會讓每一筆都逾時，不必讓使用者等完
      if (result.error) break
    }
  } finally {
    URL.revokeObjectURL(url)
  }
}
