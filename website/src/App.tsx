import { faq, hero, links, nav, source, ui, type Lang } from './content/site'
import { LangContext, useLang } from './lang'
import { Hero } from './sections/Hero'
import { TryIt } from './sections/TryIt'
import { Guide } from './sections/Guide'
import { Features } from './sections/Features'
import { Banks } from './sections/Banks'
import { Install } from './sections/Install'
import { CopyButton } from './CopyButton'
import release from './content/release.json'

export function App({ lang }: { lang: Lang }) {
  return (
    <LangContext value={lang}>
      <Header />
      <main id="main">
        <Hero />
        <TryIt />
        <Guide />
        <Features />
        <Banks />
        <Install />
        <Source />
        <Faq />
      </main>
      <Footer />
    </LangContext>
  )
}

function Header() {
  const { t, file, lang } = useLang()
  return (
    <>
      <a className="skip" href="#main">
        {t(ui.skip)}
      </a>
      <header className="top">
        <div className="wrap">
          <a className="brand" href="#main" aria-label={t(ui.home)}>
            <img src={file('icon.png')} alt="" width="32" height="32" />
            EZCS
          </a>
          <nav aria-label={t(ui.navLabel)}>
            {nav.map((item) => (
              <a key={item.href} href={item.href}>
                {t(item.label)}
              </a>
            ))}
          </nav>
          <a className="lang" href={lang === 'zh' ? './en/' : '../'} hrefLang={lang === 'zh' ? 'en' : 'zh-Hant-TW'}>
            {t(ui.switchTo)}
          </a>
          <a className="button small" href="#install">
            {t(hero.download)}
          </a>
        </div>
      </header>
    </>
  )
}

function Source() {
  const { t } = useLang()
  return (
    <section id="source">
      <div className="wrap source">
        <div>
          <h2>{t(source.title)}</h2>
          <p className="intro">{t(source.body)}</p>
          <ul className="source-links">
            {source.actions.map((action) => (
              <li key={action.href}>
                <a href={action.href}>{t(action.label)}</a>
                <span>{t(action.note)}</span>
              </li>
            ))}
          </ul>
        </div>
        <div>
          <div className="code-head">
            <span>{t(source.build)}</span>
            <CopyButton text={source.commands} label={t(source.copy)} />
          </div>
          <pre className="code">
            <code>{source.commands}</code>
          </pre>
          <p className="fine">{t(source.license)}</p>
        </div>
      </div>
    </section>
  )
}

function Faq() {
  const { t } = useLang()
  return (
    <section id="faq">
      <div className="wrap faq">
        <h2>{t(faq.title)}</h2>
        <div>
          {faq.items.map((item) => (
            <details key={item.q.en}>
              <summary>{t(item.q)}</summary>
              <p>{t(item.a)}</p>
            </details>
          ))}
        </div>
      </div>
    </section>
  )
}

function Footer() {
  const { t } = useLang()
  return (
    <footer>
      <div className="wrap">
        <p>{t(ui.footer)}</p>
        <p>
          <a href={links.repo}>GitHub</a>
          <a href={links.releases}>EZCS {release.version}</a>
          <a href={links.issues}>{t(source.actions[1].label)}</a>
        </p>
      </div>
    </footer>
  )
}
