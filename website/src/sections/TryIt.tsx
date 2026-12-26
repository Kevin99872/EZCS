import { useRef, useState, type KeyboardEvent } from 'react'
import { tryIt } from '../content/site'
import { Editor } from '../Editor'
import { Icon } from '../Icon'
import { judge, type Outcome } from '../judge'
import { useLang } from '../lang'
import { reducedMotion } from '../motion'
import { Pane } from '../Pane'

/** 瀏覽器判題幾乎瞬間完成，稍微間隔才看得出是逐筆比對 */
const CASE_INTERVAL = 150

export function TryIt() {
  const { t } = useLang()
  const [code, setCode] = useState(t(tryIt.starter))
  const [outcomes, setOutcomes] = useState<Outcome[]>([])
  const [status, setStatus] = useState<'idle' | 'running' | 'done'>('idle')
  const attempt = useRef(0)

  const submit = async () => {
    if (status === 'running') return
    // 判題途中若按了還原或看解答，舊的結果就不再寫入
    const id = ++attempt.current
    const interval = reducedMotion() ? 0 : CASE_INTERVAL
    setStatus('running')
    setOutcomes([])
    await judge(code, tryIt.cases, async (_, outcome) => {
      if (id !== attempt.current) return
      setOutcomes((all) => [...all, outcome])
      if (interval) await new Promise((resolve) => setTimeout(resolve, interval))
    })
    if (id === attempt.current) setStatus('done')
  }

  const replace = (next: string) => {
    attempt.current++
    setCode(next)
    setOutcomes([])
    setStatus('idle')
  }

  const onKeyDown = (event: KeyboardEvent) => {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault()
      submit()
    }
  }

  const failed = outcomes.some((o) => !o.ok)
  const verdict = status === 'idle' ? 'idle' : status === 'running' ? 'running' : failed ? 'wrong' : 'correct'

  return (
    <section id="try">
      <div className="wrap">
        <h2 data-reveal="title">{t(tryIt.title)}</h2>
        <p className="intro">{t(tryIt.body)}</p>
        <div className="workbench" data-reveal="block">
          <Pane title={t(tryIt.question)} note={<span className="mono">{tryIt.code}</span>} className="question">
            <h3>{t(tryIt.name)}</h3>
            <p>{t(tryIt.statement)}</p>
            <dl className="sample">
              <div>
                <dt>{t(tryIt.sampleIn)}</dt>
                <dd>{tryIt.cases[0].input}</dd>
              </div>
              <div>
                <dt>{t(tryIt.sampleOut)}</dt>
                <dd>{tryIt.cases[0].expected}</dd>
              </div>
            </dl>
            <p className="fine">{t(tryIt.note)}</p>
          </Pane>

          <Pane title={<label htmlFor="answer">{t(tryIt.editor)}</label>} className="answer">
            <Editor id="answer" value={code} onChange={setCode} onKeyDown={onKeyDown} />
            <div className="run">
              <button type="button" className="button" onClick={submit} aria-disabled={status === 'running'} aria-keyshortcuts="Control+Enter Meta+Enter">
                {status === 'running' ? <span className="spinner" aria-hidden="true" /> : <Icon name="play" />}
                {t(tryIt.submit)}
              </button>
              <button type="button" className="text-button" onClick={() => replace(t(tryIt.starter))}>
                {t(tryIt.reset)}
              </button>
              <button type="button" className="text-button" onClick={() => replace(t(tryIt.solution))}>
                {t(tryIt.reveal)}
              </button>
            </div>

            <div className="results" data-verdict={verdict}>
              <div className="results-head">
                <p role="status">{t(tryIt[verdict])}</p>
                {verdict === 'correct' && (
                  <a className="button download" href="#install">
                    <Icon name="download" />
                    {t(tryIt.next)}
                  </a>
                )}
              </div>
              <table aria-label={t(tryIt.results)}>
                <thead>
                  <tr>
                    <th scope="col">{t(tryIt.caseLabel)}</th>
                    <th scope="col">{t(tryIt.input)}</th>
                    <th scope="col">{t(tryIt.expected)}</th>
                    <th scope="col">{t(tryIt.actual)}</th>
                  </tr>
                </thead>
                <tbody>
                  {tryIt.cases.map((test, index) => {
                    const outcome = outcomes[index]
                    const state = outcome ? (outcome.ok ? 'pass' : 'fail') : status === 'running' && index === outcomes.length ? 'running' : 'none'
                    return (
                      <tr key={test.input} data-state={state}>
                        <th scope="row">
                          <span className="case-mark">
                            {outcome && <Icon name={outcome.ok ? 'check' : 'cross'} />}
                            {state === 'running' && <span className="spinner" aria-hidden="true" />}
                          </span>
                          {index + 1}
                          {outcome && <span className="sr"> {t(outcome.ok ? tryIt.passed : tryIt.failed)}</span>}
                        </th>
                        <td>{test.input}</td>
                        <td>{test.expected}</td>
                        <td>
                          <div>{outcome && (outcome.error ? t(tryIt.timeout) : outcome.actual || t(tryIt.empty))}</div>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          </Pane>
        </div>
      </div>
    </section>
  )
}
