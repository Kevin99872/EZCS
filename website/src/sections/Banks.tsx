import type { CSSProperties } from 'react'
import { banks, banksText, REPO } from '../content/site'
import { CopyButton } from '../CopyButton'
import { useLang } from '../lang'
import { order } from '../motion'

export function Banks() {
  const { t, lang } = useLang()
  return (
    <section id="banks">
      <div className="wrap">
        <h2 data-reveal="title">{t(banksText.title)}</h2>
        <p className="intro">{t(banksText.body)}</p>
        <table className="banks" data-reveal="rows">
          <thead>
            <tr>
              <th scope="col">{t(banksText.bank)}</th>
              <th scope="col" className="number">
                {t(banksText.count)}
              </th>
              <th scope="col">{t(banksText.actions)}</th>
            </tr>
          </thead>
          <tbody>
            {banks.map((bank, index) => {
              const url = `${REPO}/raw/main/${bank.dir}/${bank.file}`
              const name = t(bank.name)
              return (
                <tr key={bank.file} style={order(index)}>
                  <th scope="row">
                    {name}
                    <span className="ticks" style={{ '--n': Math.round(bank.count / 10) } as CSSProperties} aria-hidden="true" />
                  </th>
                  <td className="number">{bank.count}</td>
                  <td>
                    <div className="bank-actions">
                      <CopyButton text={url} label={t(banksText.copy)} name={name} />
                      <a href={url} aria-label={`${t(banksText.file)} ${name}`}>
                        {t(banksText.file)}
                      </a>
                      <a href={`${REPO}/tree/main/${bank.dir}`} aria-label={`${t(banksText.browse)} ${name}`}>
                        {t(banksText.browse)}
                      </a>
                    </div>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
        <p className="fine">
          {[banksText.scale, banksText.own, banksText.disclaimer].map(t).join(lang === 'zh' ? '' : ' ')}
        </p>
      </div>
    </section>
  )
}
