// 列出文案用到的所有字元 (ASCII 一律包含)
import { readFile } from 'node:fs/promises'

export async function usedCharacters() {
  const source = await readFile(new URL('../src/content/site.ts', import.meta.url), 'utf8')
  const ascii = Array.from({ length: 95 }, (_, i) => String.fromCharCode(32 + i))
  const others = [...source].filter((c) => c.codePointAt(0) > 126)
  return [...new Set([...ascii, ...others])].sort().join('')
}
