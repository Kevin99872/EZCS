import { renderToString } from 'react-dom/server'
import { App } from './App'
import type { Lang } from './content/site'

export { faq, meta } from './content/site'
export { default as release } from './content/release.json'

export const render = (lang: Lang) => renderToString(<App lang={lang} />)
