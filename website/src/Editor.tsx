import type { KeyboardEvent } from 'react'

const tokens =
  /(\/\/.*|\/\*[\s\S]*?(?:\*\/|$))|("(?:\\.|[^"\\\n])*"?|'(?:\\.|[^'\\\n])*'?|`(?:\\.|[^`\\])*`?)|\b(const|let|var|function|return|if|else|for|while|do|of|in|new|try|catch|true|false|null|undefined)\b|\b(\d+(?:\.\d+)?)\b/g
const kinds = ['comment', 'string', 'keyword', 'number']

function highlight(code: string) {
  const parts = []
  let last = 0
  for (const match of code.matchAll(tokens)) {
    const kind = kinds[match.slice(1).findIndex((group) => group !== undefined)]
    parts.push(
      code.slice(last, match.index),
      <span key={match.index} className={`token-${kind}`}>
        {match[0]}
      </span>,
    )
    last = match.index + match[0].length
  }
  parts.push(code.slice(last))
  return parts
}

/** 有行號與語法顏色的輸入框：上色的 pre 墊在透明文字的 textarea 下方，兩者重疊並一起長高 */
export function Editor({
  id,
  value,
  onChange,
  onKeyDown,
}: {
  id: string
  value: string
  onChange: (value: string) => void
  onKeyDown: (event: KeyboardEvent) => void
}) {
  return (
    <div className="editor">
      <div className="editor-lines" aria-hidden="true">
        {value.split('\n').map((_, index) => (
          <span key={index}>{index + 1}</span>
        ))}
      </div>
      <div className="editor-scroll">
        <div className="editor-stack">
          <pre aria-hidden="true">
            {highlight(value)}
            {'\n'}
          </pre>
          <textarea
            id={id}
            value={value}
            onChange={(event) => onChange(event.target.value)}
            onKeyDown={onKeyDown}
            wrap="off"
            rows={1}
            spellCheck={false}
            autoCapitalize="off"
            autoCorrect="off"
          />
        </div>
      </div>
    </div>
  )
}
