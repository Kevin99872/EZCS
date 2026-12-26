import type { ReactNode } from 'react'

/** 編輯器裡的一格面板：標題列加內容 */
export function Pane({ title, note, className = '', children }: { title: ReactNode; note?: ReactNode; className?: string; children: ReactNode }) {
  return (
    <div className={`pane ${className}`}>
      <div className="pane-bar">
        <span className="pane-title">{title}</span>
        {note}
      </div>
      {children}
    </div>
  )
}
