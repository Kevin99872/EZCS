/** 終端機指令，每行前面的 $ 由樣式加上，選取複製時不會帶到 */
export function Commands({ text }: { text: string }) {
  return (
    <pre className="commands">
      {text.split('\n').map((line) => (
        <code key={line}>{line}</code>
      ))}
    </pre>
  )
}
