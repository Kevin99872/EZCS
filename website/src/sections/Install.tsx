import { useEffect, useState } from 'react'
import { install, links, source, type Os } from '../content/site'
import release from '../content/release.json'
import { CopyButton } from '../CopyButton'
import { useLang } from '../lang'

const asset = (match: string) => release.assets.find((a) => a.name.endsWith(match))

function detectOs(): Os {
  const agent = navigator.userAgent
  if (/Mac/i.test(agent)) return 'macos'
  if (/Linux|X11/i.test(agent) && !/Android/i.test(agent)) return 'linux'
  return 'windows'
}

export function Install() {
  const { t, lang } = useLang()
  const [selected, setSelected] = useState<Os>('windows')
  useEffect(() => setSelected(detectOs()), [])

  const os = install.os.find((entry) => entry.id === selected)!
  const command = os.command?.replace('{deb}', asset('amd64.deb')?.name ?? 'ezcs_amd64.deb')
  const checksum = asset('SHA256SUMS.txt')

  return (
    <section id="install">
      <div className="wrap">
        <h2>
          {t(install.title)} EZCS {release.version}
        </h2>
        <p className="intro">{t(install.body)}</p>

        <fieldset className="os">
          <legend className="sr">{t(install.osLabel)}</legend>
          {install.os.map((entry) => (
            <label key={entry.id}>
              <input type="radio" name="os" value={entry.id} checked={entry.id === selected} onChange={() => setSelected(entry.id)} />
              <span className="bubble dot" data-mark={entry.id === selected ? 'ink' : 'none'} />
              {entry.name}
            </label>
          ))}
        </fieldset>

        <div className="install">
          <div>
            <p>{t(os.requires)}</p>
            <ul className="files">
              {os.files.map((entry, index) => {
                const found = asset(entry.match)
                return (
                  <li key={entry.match}>
                    <a className={index === 0 || os.id !== 'windows' ? 'button' : 'button quiet'} href={found?.url ?? links.releases}>
                      {t(entry.label)}
                    </a>
                    {found && <span>{Math.round(found.size / 1e6)} MB</span>}
                  </li>
                )
              })}
            </ul>
          </div>
          <div>
            <ol className="steps">
              {os.steps[lang].map((step) => (
                <li key={step}>{step}</li>
              ))}
            </ol>
            {command && (
              <div className="command">
                <pre className="code">
                  <code>{command}</code>
                </pre>
                <CopyButton text={command} label={t(source.copy)} />
              </div>
            )}
          </div>
        </div>
        <p className="fine">
          <a href={links.releases}>{t(install.allFiles)}</a>
          {checksum && <a href={checksum.url}>{t(install.checksum)}</a>}
        </p>
      </div>
    </section>
  )
}
