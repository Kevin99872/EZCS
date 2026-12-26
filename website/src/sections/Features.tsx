import { features, languages } from '../content/site'
import { useLang } from '../lang'
import { order } from '../motion'
import { Icon } from '../Icon'
import { Pane } from '../Pane'

export function Features() {
  const { t, file, lang } = useLang()
  return (
    <section id="features">
      <div className="wrap features">
        <div className="split">
          <div>
            <h2 data-reveal="title">{t(features.judge.title)}</h2>
            <p>{t(features.judge.body)}</p>
          </div>
          <div>
            <h3>{t(features.judge.langTitle)}</h3>
            <ul className="langs" data-reveal="marks">
              {languages.map((language, index) => (
                <li key={language.name} style={order(index)} data-auto={language.auto}>
                  {language.auto && <Icon name="check" />}
                  {language.name}
                  <span className="sr"> {t(language.auto ? features.judge.autoKey : features.judge.manualKey)}</span>
                </li>
              ))}
            </ul>
            <p className="legend" aria-hidden="true">
              <span data-auto="true">
                <Icon name="check" /> {t(features.judge.autoKey)}
              </span>
              <span>{t(features.judge.manualKey)}</span>
            </p>
          </div>
        </div>

        {([
          [features.offline, 'bank'],
          [features.ai, 'localai'],
        ] as const).map(([feature, shot]) => (
          <div className="feature-shot" key={shot} data-reveal="scan">
            <div>
              <h2>{t(feature.title)}</h2>
              <p>{t(feature.body)}</p>
            </div>
            <Pane title={t(feature.pane)}>
              <img src={file(`media/shots/${shot}.${lang}.webp`)} alt={t(feature.alt)} width="1920" height="1080" loading="lazy" />
            </Pane>
          </div>
        ))}
      </div>
    </section>
  )
}
