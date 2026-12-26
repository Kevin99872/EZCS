import { useRef, useState, type CSSProperties, type KeyboardEvent } from 'react'
import { guide, type GuideId, type Lang } from '../content/site'
import mediaJson from '../content/media.json'
import { useLang } from '../lang'

type Clip = { duration: number; chapters: { t: number; title: string }[] }
const media = mediaJson as unknown as Record<GuideId, Record<Lang, Clip>>

const clock = (seconds: number) => `${Math.floor(seconds / 60)}:${String(Math.floor(seconds % 60)).padStart(2, '0')}`

export function Guide() {
  const { t, file, lang } = useLang()
  const [selected, setSelected] = useState(0)
  const [time, setTime] = useState(0)
  const video = useRef<HTMLVideoElement>(null)
  const tabs = useRef<(HTMLButtonElement | null)[]>([])

  const item = guide.items[selected]
  const clip = media[item.id][lang]
  const current = clip.chapters.findLastIndex((chapter) => time >= chapter.t - 0.05)

  // 目前章節播放到的比例
  const start = clip.chapters[current]?.t ?? 0
  const end = clip.chapters[current + 1]?.t ?? clip.duration
  const played = Math.min(1, Math.max(0, (time - start) / (end - start)))

  const select = (index: number) => {
    setSelected(index)
    setTime(0)
  }

  const onKeyDown = (event: KeyboardEvent) => {
    const step = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 }[event.key]
    if (!step) return
    event.preventDefault()
    const next = (selected + step + guide.items.length) % guide.items.length
    select(next)
    tabs.current[next]?.focus()
  }

  const jump = (seconds: number) => {
    const v = video.current
    if (!v) return
    v.currentTime = seconds
    setTime(seconds)
    v.play().catch(() => {})
  }

  return (
    <section id="guide">
      <div className="wrap">
        <h2 data-reveal="title">{t(guide.title)}</h2>
        <p className="intro">{t(guide.body)}</p>
        <div className="pane guide" data-reveal="block">
          <div className="guide-tabs" role="tablist" aria-label={t(guide.title)} onKeyDown={onKeyDown}>
            {guide.items.map((entry, index) => (
              <button
                key={entry.id}
                ref={(element) => {
                  tabs.current[index] = element
                }}
                type="button"
                role="tab"
                id={`guide-tab-${entry.id}`}
                aria-controls="guide-panel"
                aria-selected={index === selected}
                tabIndex={index === selected ? 0 : -1}
                onClick={() => select(index)}
              >
                <span>{t(entry.title)}</span>
                <time>{clock(media[entry.id][lang].duration)}</time>
              </button>
            ))}
          </div>

          <div className="guide-panel" role="tabpanel" id="guide-panel" aria-labelledby={`guide-tab-${item.id}`}>
            <div className="guide-screen">
              {/* key 讓切換影片時整個元素重建，字幕軌才會跟著換 */}
              <video
                key={item.id}
                ref={video}
                controls
                playsInline
                preload="none"
                width="1920"
                height="1080"
                poster={file(`media/${item.id}.${lang}.webp`)}
                aria-label={t(item.title)}
                onTimeUpdate={(event) => setTime(event.currentTarget.currentTime)}
              >
                <source src={file(`media/${item.id}.${lang}.mp4`)} type="video/mp4" />
                <track
                  default
                  kind="captions"
                  srcLang={lang === 'zh' ? 'zh-Hant-TW' : 'en'}
                  label={lang === 'zh' ? '繁體中文' : 'English'}
                  src={file(`media/${item.id}.${lang}.vtt`)}
                />
              </video>
            </div>
            <div className="guide-notes" key={item.id}>
              <div>
                <p>{t(item.body)}</p>
                {item.note && <p className="fine">{t(item.note)}</p>}
              </div>
              <ol className="chapters" aria-label={t(guide.chapters)}>
                {clip.chapters.map((chapter, index) => (
                  <li key={chapter.t}>
                    <button
                      type="button"
                      onClick={() => jump(chapter.t)}
                      aria-current={index === current ? 'step' : undefined}
                      style={index === current ? ({ '--played': played } as CSSProperties) : undefined}
                    >
                      <time>{clock(chapter.t)}</time>
                      {chapter.title}
                    </button>
                  </li>
                ))}
              </ol>
            </div>
          </div>
        </div>
      </div>
    </section>
  )
}
