import { useEffect, useState } from 'react'
import { banksText, ui } from './content/site'
import { useLang } from './lang'

/** 複製文字；name 讓螢幕閱讀器分得出同名的按鈕 */
export function CopyButton({ text, label, name }: { text: string; label: string; name?: string }) {
  const { t } = useLang()
  const [state, setState] = useState<'idle' | 'done' | 'failed'>('idle')

  useEffect(() => {
    if (state === 'idle') return
    const timer = setTimeout(() => setState('idle'), 2500)
    return () => clearTimeout(timer)
  }, [state])

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(text)
      setState('done')
    } catch {
      setState('failed')
    }
  }

  return (
    <button type="button" className="copy" data-state={state} onClick={copy}>
      <span aria-live="polite">{state === 'done' ? t(ui.copied) : state === 'failed' ? t(banksText.copyFailed) : label}</span>
      {name && <span className="sr"> {name}</span>}
    </button>
  )
}
