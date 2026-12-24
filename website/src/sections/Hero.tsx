import { useEffect, useRef, useState } from 'react'
import { hero } from '../content/site'
import release from '../content/release.json'
import { useLang } from '../lang'

export function Hero() {
  const { t, file, lang } = useLang()
  const video = useRef<HTMLVideoElement>(null)
  const [playing, setPlaying] = useState(false)

  // 系統設定「減少動態效果」時停在封面，由使用者決定要不要播放
  useEffect(() => {
    if (!matchMedia('(prefers-reduced-motion: reduce)').matches) video.current?.play().catch(() => {})
  }, [])

  const toggle = () => {
    const v = video.current
    if (!v) return
    if (v.paused) v.play().catch(() => {})
    else v.pause()
  }

  return (
    <div className="hero">
      <div className="wrap">
        <h1>
          {hero.title[lang].map((part) => (
            <span key={part}>{part}</span>
          ))}
        </h1>
        <div className="hero-side">
          <p>{t(hero.body)}</p>
          <div className="actions">
            <a className="button" href="#install">
              {t(hero.download)} EZCS {release.version}
            </a>
            <a className="button quiet" href="#guide">
              {t(hero.watch)}
            </a>
          </div>
          <p className="fine">{t(hero.platforms)}</p>
        </div>
        <div className="screen hero-screen">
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
            <svg viewBox="0 0 16 16" width="16" height="16" aria-hidden="true">
              <path d={playing ? 'M4 3h3v10H4zM9 3h3v10H9z' : 'M5 3l8 5-8 5z'} fill="currentColor" />
            </svg>
          </button>
        </div>
      </div>
    </div>
  )
}
