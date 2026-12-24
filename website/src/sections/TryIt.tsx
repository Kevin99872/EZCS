import { useState, type KeyboardEvent } from 'react'
import { tryIt } from '../content/site'
import { judge, type Outcome } from '../judge'
import { useLang } from '../lang'

export function TryIt() {
  const { t } = useLang()
  const [code, setCode] = useState(t(tryIt.starter))
  const [outcomes, setOutcomes] = useState<Outcome[]>([])
  const [status, setStatus] = useState<'idle' | 'running' | 'done'>('idle')

  const submit = async () => {
    if (status === 'running') return
    setStatus('running')
    setOutcomes([])
    await judge(code, tryIt.cases, (_, outcome) => setOutcomes((all) => [...all, outcome]))
    setStatus('done')
  }

  const replace = (next: string) => {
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

  const failedAt = outcomes.findIndex((o) => !o.ok)
  const failed = failedAt >= 0 ? outcomes[failedAt] : undefined
  const verdict = status === 'idle' ? 'idle' : status === 'running' ? 'running' : failed ? 'wrong' : 'correct'

  return (
    <section id="try">
      <div className="wrap">
        <h2>{t(tryIt.title)}</h2>
        <p className="intro">{t(tryIt.body)}</p>
        <div className="sheet">
          <div className="sheet-question">
            <p className="question-code">{tryIt.code}</p>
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
          </div>

          <div className="sheet-answer">
            <label htmlFor="answer">{t(tryIt.editor)}</label>
            <textarea
              id="answer"
              value={code}
              onChange={(event) => setCode(event.target.value)}
              onKeyDown={onKeyDown}
              spellCheck={false}
              autoCapitalize="off"
              autoCorrect="off"
              rows={6}
            />
            <div className="actions">
              <button type="button" className="button" onClick={submit} aria-disabled={status === 'running'}>
                {t(tryIt.submit)}
              </button>
              <button type="button" className="text-button" onClick={() => replace(t(tryIt.starter))}>
                {t(tryIt.reset)}
              </button>
              <button type="button" className="text-button" onClick={() => replace(t(tryIt.solution))}>
                {t(tryIt.reveal)}
              </button>
            </div>

            <div className="verdict" data-verdict={verdict}>
              <ol className="marks" aria-label={t(tryIt.caseLabel)}>
                {tryIt.cases.map((test, index) => {
                  const outcome = outcomes[index]
                  return (
                    <li key={test.input} className="bubble" data-mark={outcome ? (outcome.ok ? 'pass' : 'fail') : 'none'}>
                      {index + 1}
                      {outcome && <span className="sr"> {t(outcome.ok ? tryIt.passed : tryIt.failed)}</span>}
                    </li>
                  )
                })}
              </ol>
              <div role="status">
                <p className="verdict-text">{t(tryIt[verdict])}</p>
                {status === 'done' && failed && (
                  <dl className="diff">
                    <div>
                      <dt>
                        {t(tryIt.caseLabel)} {failedAt + 1} {t(tryIt.input)}
                      </dt>
                      <dd>{tryIt.cases[failedAt].input}</dd>
                    </div>
                    <div>
                      <dt>{t(tryIt.expected)}</dt>
                      <dd>{tryIt.cases[failedAt].expected}</dd>
                    </div>
                    <div>
                      <dt>{t(tryIt.actual)}</dt>
                      <dd>{failed.error ? t(tryIt.timeout) : failed.actual || t(tryIt.empty)}</dd>
                    </div>
                  </dl>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  )
}
