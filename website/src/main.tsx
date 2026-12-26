import { createRoot, hydrateRoot } from 'react-dom/client'
import { App } from './App'
import './styles.css'
import './motion.css'

const container = document.getElementById('root')!
const lang = /\/en\/(index\.html)?$/.test(location.pathname) ? 'en' : 'zh'
const app = <App lang={lang} />

// 正式版已預先產生 HTML，接手即可；開發模式則直接繪製
if (container.firstElementChild) hydrateRoot(container, app)
else createRoot(container).render(app)
