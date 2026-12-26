import { useState } from 'react'
import { install, links, source, type Os } from '../content/site'
import release from '../content/release.json'
import { Commands } from '../Commands'
import { CopyButton } from '../CopyButton'
import { useDevice } from '../device'
import { Icon } from '../Icon'
import { Pane } from '../Pane'
import { useLang } from '../lang'

const asset = (match: string) => release.assets.find((a) => a.name.endsWith(match))

export function Install() {
  const { t, lang } = useLang()
  const device = useDevice()
  const [picked, setPicked] = useState<Os>()
  const selected = picked ?? device?.os ?? 'windows'

  const os = install.os.find((entry) => entry.id === selected)!
  const command = os.command?.replace('{deb}', asset('amd64.deb')?.name ?? 'ezcs_amd64.deb')
  const checksum = asset('SHA256SUMS.txt')

  return (
    <section id="install">
      <div className="wrap">
        <h2 data-reveal="title">
          {t(install.title)} EZCS {release.version}
        </h2>
        <p className="intro">{t(install.body)}</p>

        <fieldset className="os">
          <legend className="sr">{t(install.osLabel)}</legend>
          {install.os.map((entry) => (
            <label key={entry.id}>
              <input type="radio" name="os" value={entry.id} checked={entry.id === selected} onChange={() => setPicked(entry.id)} />
              <span>{entry.name}</span>
            </label>
          ))}
        </fieldset>

        {/* key 讓切換作業系統時重播進場效果 */}
        <div className="install split" key={os.id}>
          <div>
            <p>{t(os.requires)}</p>
            <ul className="files">
              {os.files.map((entry, index) => {
                const found = asset(entry.match)
                return (
                  <li key={entry.match}>
                    <a className={index === 0 || os.id !== 'windows' ? 'button download' : 'button download quiet'} href={found?.url ?? links.releases}>
                      <Icon name="download" />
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
              <Pane title={t(source.terminal)} className="terminal" note={<CopyButton text={command} label={t(source.copy)} />}>
                <Commands text={command} />
              </Pane>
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
