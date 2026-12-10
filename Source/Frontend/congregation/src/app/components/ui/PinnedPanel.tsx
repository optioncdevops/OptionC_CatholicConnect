import type { ReactNode } from 'react'

export interface PinnedPanelProps {
  /** Id of the panel (`panelAIChat`). */
  id?: string
  /** Stays at the top while the content scrolls (a tab row). */
  header?: ReactNode
  /** Stays at the bottom while the content scrolls (a message box). */
  footer?: ReactNode
  children?: ReactNode
}

/**
 * A column that fills the height of its parent (a drawer or a dialog body): the `header` and the `footer` keep their own height and the content between them takes
 * the rest and scrolls. A child that should fill the content and scroll itself (a message list) can use `flex-1` and `min-h-0`.
 */
export function PinnedPanel({ id, header, footer, children }: PinnedPanelProps) {
  return (
    <div id={id} className="flex h-full min-h-0 flex-col gap-3">
      {header ? <div className="shrink-0">{header}</div> : null}
      <div className="-m-1 flex min-h-0 flex-1 flex-col overflow-y-auto p-1">{children}</div>
      {footer ? <div className="shrink-0">{footer}</div> : null}
    </div>
  )
}
