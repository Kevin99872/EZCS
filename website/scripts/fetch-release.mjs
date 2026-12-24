// 從 GitHub Releases 取得最新版本與檔案大小，寫入 src/content/release.json
// 取不到時保留現有檔案，不讓網站因為 GitHub API 暫時失敗而無法建置
import { writeFile } from 'node:fs/promises'

const target = new URL('../src/content/release.json', import.meta.url)
const headers = { Accept: 'application/vnd.github+json', 'User-Agent': 'ezcs-website' }
if (process.env.GITHUB_TOKEN) headers.Authorization = `Bearer ${process.env.GITHUB_TOKEN}`

try {
  const res = await fetch('https://api.github.com/repos/Kevin99872/EZCS/releases/latest', {
    headers,
    signal: AbortSignal.timeout(15000),
  })
  if (!res.ok) throw new Error(`HTTP ${res.status}`)
  const release = await res.json()
  const data = {
    version: release.tag_name.replace(/^v/, ''),
    date: release.published_at.slice(0, 10),
    assets: release.assets.map((a) => ({ name: a.name, size: a.size, url: a.browser_download_url })),
  }
  await writeFile(target, JSON.stringify(data, null, 2) + '\n')
  console.log(`release.json: ${data.version}, ${data.assets.length} files`)
} catch (error) {
  console.warn(`無法取得最新版本，沿用現有的 release.json (${error.message})`)
}
