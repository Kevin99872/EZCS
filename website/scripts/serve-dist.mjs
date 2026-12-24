// 模擬 GitHub Pages 預覽 dist：預設掛在 /EZCS/，加上 --root 則模擬自訂網域
// 支援 Range，影片才能拖曳進度
import { createServer } from 'node:http'
import { createReadStream } from 'node:fs'
import { stat } from 'node:fs/promises'
import { extname, join, normalize } from 'node:path'
import { fileURLToPath } from 'node:url'

const dist = fileURLToPath(new URL('../dist/', import.meta.url))
const base = process.argv.includes('--root') ? '/' : '/EZCS/'
const port = Number(process.env.PORT || 4173)
const types = {
  '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.css': 'text/css', '.png': 'image/png', '.webp': 'image/webp',
  '.mp4': 'video/mp4', '.vtt': 'text/vtt; charset=utf-8', '.woff2': 'font/woff2', '.xml': 'application/xml', '.txt': 'text/plain',
}

createServer(async (req, res) => {
  const path = decodeURIComponent(new URL(req.url, 'http://localhost').pathname)
  if (path === '/' && base !== '/') return res.writeHead(302, { Location: base }).end()
  let file = path.startsWith(base) ? join(dist, normalize(path.slice(base.length))) : ''
  let info = join(file, '/').startsWith(dist) ? await stat(file).catch(() => null) : null
  if (info?.isDirectory()) info = await stat((file = join(file, 'index.html'))).catch(() => null)
  const status = info ? 200 : 404
  if (!info) info = await stat((file = join(dist, '404.html')))
  const headers = { 'Content-Type': types[extname(file)] ?? 'application/octet-stream', 'Accept-Ranges': 'bytes' }
  const range = status === 200 && /^bytes=(\d+)-(\d*)$/.exec(req.headers.range ?? '')
  if (range) {
    const start = Number(range[1])
    const end = range[2] ? Math.min(Number(range[2]), info.size - 1) : info.size - 1
    res.writeHead(206, { ...headers, 'Content-Range': `bytes ${start}-${end}/${info.size}`, 'Content-Length': end - start + 1 })
    return createReadStream(file, { start, end }).pipe(res)
  }
  res.writeHead(status, { ...headers, 'Content-Length': info.size })
  createReadStream(file).pipe(res)
}).listen(port, '127.0.0.1', () => console.log(`http://localhost:${port}${base}`))
