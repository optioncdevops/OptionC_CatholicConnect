import type { ReactNode } from 'react'
import { CardLevelContext } from '../ui/Card'
import { claimTitleSlot } from './pageHeaderSlot'

/**
 * The one panel of a page that holds several blocks (a link, tabs, a grid): the page title band is drawn at its top (the way a table card or a form panel takes it) and
 * everything of the page sits inside, so the page reads as a single panel. Blocks inside use the secondary card and `level="secondary"` tables (F-28).
 */
export function PagePanel({ children }: { children: ReactNode }) {
  return (
    <div className="overflow-hidden rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="empty:hidden" />
      <CardLevelContext.Provider value="secondary"><div className="space-y-4 p-3 sm:p-4">{children}</div></CardLevelContext.Provider>
    </div>
  )
}
