import type { ReactNode } from 'react'

/** The padded body of a one-panel overview page on a quiet neutral tint, so the white cards read as raised pieces of one bento composition; the cards divide the page, not hairlines. */
export function PanelBody({ children }: { children: ReactNode }) {
  return <div className="min-w-0 bg-surface-muted/50 p-3 sm:p-4 dark:bg-transparent">{children}</div>
}
