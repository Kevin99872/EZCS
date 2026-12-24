// 建置前核對：網站寫的題數與 repo 內的 CSV 一致、下載檔存在、標題字型涵蓋所有字
import { readFile } from 'node:fs/promises'
import { existsSync } from 'node:fs'
import { usedCharacters } from './characters.mjs'

const read = (path) => readFile(new URL(path, import.meta.url), 'utf8')
const { banks, banksText, install, guide } = await import('../src/content/site.ts')
const release = JSON.parse(await read('../src/content/release.json'))
const media = JSON.parse(await read('../src/content/media.json'))
const problems = []

/** 讀出 CSV 每一列的第一欄；欄位可能含換行與跳脫的引號 */
function firstColumn(csv) {
  const values = []
  let field = ''
  let column = 0
  let quoted = false
  for (let i = 0; i < csv.length; i++) {
    const c = csv[i]
    if (quoted) {
      if (c !== '"') field += column === 0 ? c : ''
      else if (csv[i + 1] === '"') i++
      else quoted = false
    } else if (c === '"') quoted = true
    else if (c === ',' || c === '\n') {
      if (column === 0) values.push(field.trim())
      field = ''
      column = c === ',' ? column + 1 : 0
    } else if (column === 0) field += c
  }
  return values
}

let total = 0
await Promise.all(
  banks.map(async (bank) => {
    const path = `../../${bank.dir}/${bank.file}`
    if (!existsSync(new URL(path, import.meta.url))) return problems.push(`找不到題庫 ${bank.dir}/${bank.file}`)
    const codes = new Set(firstColumn((await read(path)).replace(/^\uFEFF/, '')).slice(1).filter(Boolean))
    total += codes.size
    if (codes.size !== bank.count) problems.push(`${bank.name.zh}: 網站寫 ${bank.count} 題，CSV 有 ${codes.size} 題`)
  }),
)
for (const title of Object.values(banksText.title)) {
  if (!title.includes(String(banks.length)) || !title.includes(total.toLocaleString('en-US')))
    problems.push(`題庫標題「${title}」應為 ${banks.length} 份、${total.toLocaleString('en-US')} 題`)
}

for (const os of install.os)
  for (const file of os.files)
    if (!release.assets.some((a) => a.name.endsWith(file.match))) problems.push(`Release ${release.version} 沒有 *${file.match}`)

for (const id of ['hero', ...guide.items.map((item) => item.id)])
  for (const lang of ['zh', 'en']) {
    const kinds = id === 'hero' ? ['mp4', 'webp'] : ['mp4', 'webp', 'vtt']
    for (const ext of kinds)
      if (!existsSync(new URL(`../public/media/${id}.${lang}.${ext}`, import.meta.url))) problems.push(`缺少 media/${id}.${lang}.${ext}`)
    if (id !== 'hero' && !media[id]?.[lang]?.chapters?.length) problems.push(`media.json 缺少 ${id}.${lang} 的章節`)
  }

const covered = new Set(await read('../src/fonts/ezcs-display.chars.txt'))
const missing = [...(await usedCharacters())].filter((c) => !covered.has(c))
// 缺字會改用系統字型，畫面仍可閱讀，因此只提醒、不擋部署
if (missing.length) console.warn(`! 標題字型缺字：${missing.join('')}（執行 npm run font 重新產生）`)

if (problems.length) {
  console.error(problems.map((p) => `x ${p}`).join('\n'))
  process.exit(1)
}
console.log(`內容檢查通過：${banks.length} 份題庫、${total} 題，版本 ${release.version}`)
