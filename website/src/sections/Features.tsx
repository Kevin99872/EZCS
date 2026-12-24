import { features, languages } from '../content/site'
import { useLang } from '../lang'

export function Features() {
  const { t, file, lang } = useLang()
  return (
    <section id="features">
      <div className="wrap features">
        <div className="feature-judge">
          <div>
            <h2>{t(features.judge.title)}</h2>
            <p>{t(features.judge.body)}</p>
          </div>
          <div>
            <h3>{t(features.judge.langTitle)}</h3>
            <ul className="langs">
              {languages.map((language) => (
                <li key={language.name} className="bubble wide" data-mark={language.auto ? 'ink' : 'none'}>
                  {language.name}
                  <span className="sr"> {t(language.auto ? features.judge.autoKey : features.judge.manualKey)}</span>
                </li>
              ))}
            </ul>
            <p className="legend" aria-hidden="true">
              <span className="bubble dot" data-mark="ink" /> {t(features.judge.autoKey)}
              <span className="bubble dot" data-mark="none" /> {t(features.judge.manualKey)}
            </p>
          </div>
        </div>

        {([
          [features.offline, 'bank'],
          [features.ai, 'localai'],
        ] as const).map(([feature, shot]) => (
          <div className="feature-shot" key={shot}>
            <div>
              <h2>{t(feature.title)}</h2>
              <p>{t(feature.body)}</p>
            </div>
            <div className="screen">
              <img src={file(`media/shots/${shot}.${lang}.webp`)} alt={t(feature.alt)} width="1920" height="1080" loading="lazy" />
            </div>
          </div>
        ))}
      </div>
    </section>
  )
}
