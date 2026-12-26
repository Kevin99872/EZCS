import { useEffect, useRef, useState } from 'react'
import { hero } from '../content/site'
import release from '../content/release.json'
import { Icon } from '../Icon'
import { useLang } from '../lang'
import { reducedMotion } from '../motion'
import { Pane } from '../Pane'

export function Hero() {
  const { t, file, lang } = useLang()
  const video = useRef<HTMLVideoElement>(null)
  const [playing, setPlaying] = useState(false)

  // 系統設定「減少動態效果」時停在封面，由使用者決定要不要播放
  useEffect(() => {
    if (!reducedMotion()) video.current?.play().catch(() => {})
  }, [])

  const toggle = () => {
    const v = video.current
    if (!v) return
    if (v.paused) v.play().catch(() => {})
    else v.pause()
  }

  return (
    <section id="home">
      <div className="wrap">
        <h1>
          {hero.title[lang].map((part, index, parts) => (
            <span key={part}>
              {part}
              {/* 游標放在最後一段裡，才不會單獨折到下一行 */}
              {index === parts.length - 1 && <i className="caret" aria-hidden="true" />}
            </span>
          ))}
        </h1>
        <p className="intro">{t(hero.body)}</p>
        <div className="actions">
          <a className="button" href="#try">
            <Icon name="play" />
            {t(hero.try)}
          </a>
          <a className="button quiet" href="#guide">
            {t(hero.watch)}
          </a>
          <p className="fine">{t(hero.platforms)}</p>
        </div>
        <Pane title={t(hero.pane)} note={<span>EZCS {release.version}</span>} className="hero-pane">
          <video
            ref={video}
            src={file(`media/hero.${lang}.mp4`)}
            poster={file(`media/hero.${lang}.webp`)}
            width="1920"
            height="1080"
            aria-label={t(hero.videoLabel)}
            muted
            loop
            playsInline
            preload="metadata"
            onPlay={() => setPlaying(true)}
            onPause={() => setPlaying(false)}
          />
          <button type="button" className="hero-toggle" onClick={toggle} aria-label={t(playing ? hero.pause : hero.play)}>
            <Icon name={playing ? 'pause' : 'play'} />
          </button>
        </Pane>
      </div>
    </section>
  )
}
