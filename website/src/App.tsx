import { useEffect, useRef, type ReactNode } from 'react'
import { banksText, faq, hero, install, links, nav, source, ui, type Lang } from './content/site'
import { LangContext, useLang } from './lang'
import { useCurrentSection, useReveal } from './motion'
import { useDevice } from './device'
import { Hero } from './sections/Hero'
import { TryIt } from './sections/TryIt'
import { Guide } from './sections/Guide'
import { Features } from './sections/Features'
import { Banks } from './sections/Banks'
import { Install } from './sections/Install'
import { Commands } from './Commands'
import { CopyButton } from './CopyButton'
import { Icon } from './Icon'
import { Pane } from './Pane'
import release from './content/release.json'

export function App({ lang }: { lang: Lang }) {
  useReveal()
  return (
    <LangContext value={lang}>
      <Workspace>
        <Hero />
        <TryIt />
        <Guide />
        <Features />
        <Banks />
        <Install />
        <Source />
        <Faq />
      </Workspace>
      <StatusBar />
    </LangContext>
  )
}

/** 編輯器外框：左側檔案樹是導覽，上方分頁標示目前段落 */
function Workspace({ children }: { children: ReactNode }) {
  const { t, file, lang } = useLang()
  const current = useCurrentSection()
  const tree = useRef<HTMLElement>(null)
  const tab = nav.find((item) => item.href === `#${current}`) ?? nav[0]

  // 手機版的檔案樹是可左右滑動的一排，目前項目要保持在看得到的位置
  useEffect(() => {
    const list = tree.current
    const item = list?.querySelector<HTMLElement>('[aria-current]')
    if (!list || !item || list.scrollWidth <= list.clientWidth) return
    list.scrollTo({ left: item.offsetLeft - (list.clientWidth - item.offsetWidth) / 2 })
  }, [current])

  return (
    <>
      <a className="skip" href="#main">
        {t(ui.skip)}
      </a>
      <div className="app">
        <header className="side">
          <a className="brand" href="#home" aria-label={t(ui.home)}>
            <img src={file('icon.png')} alt="" width="30" height="30" />
            EZCS
          </a>
          <nav className="tree" aria-label={t(ui.navLabel)} ref={tree}>
            {nav.map((item) => (
              <a key={item.href} href={item.href} aria-current={item === tab ? 'location' : undefined}>
                <span className="ext" data-ext={item.ext} aria-hidden="true">
                  {item.ext}
                </span>
                {t(item.label)}
              </a>
            ))}
          </nav>
        </header>
        <div className="body">
          <div className="tabs">
            <span className="tab" key={tab.href} aria-hidden="true">
              <span className="ext" data-ext={tab.ext}>
                {tab.ext}
              </span>
              {t(tab.label)}
            </span>
            <a className="lang" href={lang === 'zh' ? './en/' : '../'} hrefLang={lang === 'zh' ? 'en' : 'zh-Hant-TW'} lang={lang === 'zh' ? 'en' : 'zh-Hant-TW'}>
              {t(ui.switchTo)}
            </a>
          </div>
          <main id="main">{children}</main>
          <Footer />
        </div>
      </div>
    </>
  )
}

/** 固定在底部的狀態列：閱讀進度與下載，任何位置都能直接前往安裝 */
function StatusBar() {
  const { t } = useLang()
  const device = useDevice()
  const os = install.os.find((entry) => entry.id === device?.os)
  const label = !device ? `${t(hero.download)} EZCS ${release.version}` : device.mobile ? t(ui.downloadDesktop) : t(ui.downloadFor).replace('{os}', os!.name)
  return (
    <div className="status">
      <span className="progress" aria-hidden="true" />
      <span className="status-note">{t(ui.free)}</span>
      <span className="status-note">{t(banksText.title)}</span>
      <a className="status-download" href="#install">
        <Icon name="download" />
        {label}
      </a>
    </div>
  )
}

function Source() {
  const { t } = useLang()
  return (
    <section id="source">
      <div className="wrap split">
        <div>
          <h2 data-reveal="title">{t(source.title)}</h2>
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
        <div data-reveal="block">
          <Pane title={t(source.terminal)} className="terminal" note={<CopyButton text={source.commands} label={t(source.copy)} />}>
            <p>{t(source.build)}</p>
            <Commands text={source.commands} />
          </Pane>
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
      <div className="wrap">
        <h2 data-reveal="title">{t(faq.title)}</h2>
        <div className="folds">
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
      <p>{t(ui.footer)}</p>
      <p>
        <a href={links.repo}>GitHub</a>
        <a href={links.releases}>EZCS {release.version}</a>
        <a href={links.issues}>{t(source.actions[1].label)}</a>
      </p>
    </footer>
  )
}
