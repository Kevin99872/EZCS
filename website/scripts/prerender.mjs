// 把中英文頁面預先產生成 HTML：搜尋引擎與社群預覽不必執行 JavaScript 就讀得到內容
// SITE_URL 由部署流程帶入 (含自訂網域)，只用在必須是絕對網址的標籤
import { mkdir, readFile, writeFile } from 'node:fs/promises'
import { faq, meta, release, render } from '../.ssr/entry-server.js'

const dist = new URL('../dist/', import.meta.url)
const site = (process.env.SITE_URL || 'https://kevin99872.github.io/EZCS').replace(/\/+$/, '') + '/'
const template = await readFile(new URL('index.html', dist), 'utf8')
const escape = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;')

const pages = [
  { lang: 'zh', html: 'zh-Hant-TW', locale: 'zh_TW', path: '' },
  { lang: 'en', html: 'en', locale: 'en_US', path: 'en/' },
]

for (const page of pages) {
  const title = escape(meta.title[page.lang])
  const description = escape(meta.description[page.lang])
  const url = site + page.path
  const image = `${site}og.${page.lang}.png`
  const structured = [
    {
      '@context': 'https://schema.org',
      '@type': 'SoftwareApplication',
      name: 'EZCS',
      description: meta.description[page.lang],
      applicationCategory: 'EducationalApplication',
      operatingSystem: 'Windows, macOS, Linux',
      softwareVersion: release.version,
      url,
      downloadUrl: 'https://github.com/Kevin99872/EZCS/releases/latest',
      offers: { '@type': 'Offer', price: '0', priceCurrency: 'TWD' },
    },
    {
      '@context': 'https://schema.org',
      '@type': 'FAQPage',
      mainEntity: faq.items.map((item) => ({
        '@type': 'Question',
        name: item.q[page.lang],
        acceptedAnswer: { '@type': 'Answer', text: item.a[page.lang] },
      })),
    },
  ]
  const head = `<title>${title}</title>
    <meta name="description" content="${description}" />
    <link rel="canonical" href="${url}" />
${pages.map((p) => `    <link rel="alternate" hreflang="${p.html}" href="${site}${p.path}" />`).join('\n')}
    <link rel="alternate" hreflang="x-default" href="${site}" />
    <meta property="og:type" content="website" />
    <meta property="og:site_name" content="EZCS" />
    <meta property="og:locale" content="${page.locale}" />
    <meta property="og:title" content="${title}" />
    <meta property="og:description" content="${description}" />
    <meta property="og:url" content="${url}" />
    <meta property="og:image" content="${image}" />
    <meta property="og:image:width" content="1200" />
    <meta property="og:image:height" content="630" />
    <meta name="twitter:card" content="summary_large_image" />
    <script type="application/ld+json">${JSON.stringify(structured).replace(/</g, '\\u003c')}</script>`

  let html = template
    .replace('<html lang="zh-Hant-TW">', `<html lang="${page.html}">`)
    .replace('<!--head-->', () => head)
    .replace('<!--app-->', () => render(page.lang))
  // 英文頁在 en/ 子資料夾，模板裡的相對路徑要往上一層 (內容的路徑已由 useLang 處理)
  if (page.path) html = html.replace(/(<(?:script|link)[^>]*(?:src|href)=")\.\//g, '$1../')

  await mkdir(new URL(page.path || '.', dist), { recursive: true })
  await writeFile(new URL(`${page.path}index.html`, dist), html)
}

await writeFile(
  new URL('404.html', dist),
  `<!doctype html>
<html lang="zh-Hant-TW">
  <head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <meta name="robots" content="noindex" />
    <meta name="color-scheme" content="light dark" />
    <title>找不到頁面｜EZCS</title>
    <style>
      body { margin: 0; min-height: 100vh; display: grid; place-content: center; padding: 1.5rem; font: 1rem/1.75 "Noto Sans TC", "PingFang TC", "Microsoft JhengHei UI", system-ui, sans-serif; color: light-dark(#1b2230, #e2e6ee); background: light-dark(#fff, #20252e) }
      h1 { margin: 0; font-size: 2rem } a { color: light-dark(#2b3ac4, #a5b0ff) }
    </style>
  </head>
  <body>
    <h1>找不到這個頁面</h1>
    <p>網址可能打錯，或頁面已經移動。</p>
    <p><a href="${site}">回到 EZCS 首頁</a> · <a href="${site}en/" lang="en">Go to the English site</a></p>
  </body>
</html>
`,
)
await writeFile(
  new URL('sitemap.xml', dist),
  `<?xml version="1.0" encoding="UTF-8"?>
<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
${pages.map((p) => `  <url><loc>${site}${p.path}</loc></url>`).join('\n')}
</urlset>
`,
)
await writeFile(new URL('robots.txt', dist), `User-agent: *\nAllow: /\nSitemap: ${site}sitemap.xml\n`)
console.log(`已產生 ${pages.length} 個頁面，網址基底 ${site}`)
