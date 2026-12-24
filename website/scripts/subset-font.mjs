// 標題字型子集化：只保留網站用到的字，約數十 KB
// 用法：npm run font -- <ChironGoRoundTC[wght].ttf 的路徑>
// 來源：https://github.com/google/fonts/tree/main/ofl/chirongoroundtc (SIL OFL 1.1)
import { readFile, writeFile } from 'node:fs/promises'
import subsetFont from 'subset-font'
import { usedCharacters } from './characters.mjs'

const input = process.argv[2]
if (!input) {
  console.error('請提供 ChironGoRoundTC 字型檔路徑')
  process.exit(1)
}
const text = await usedCharacters()
const font = await subsetFont(await readFile(input), text, {
  targetFormat: 'woff2',
  variationAxes: { wght: 700 },
})
const dir = new URL('../src/fonts/', import.meta.url)
await writeFile(new URL('ezcs-display.woff2', dir), font)
await writeFile(new URL('ezcs-display.chars.txt', dir), text)
console.log(`${[...text].length} 字, ${(font.length / 1024).toFixed(0)} KB`)
