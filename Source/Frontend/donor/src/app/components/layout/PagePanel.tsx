import type { ReactNode } from 'react'
import { CardLevelContext } from '../ui/Card'
import { claimTitleSlot } from './pageHeaderSlot'

/**
 * The one panel of a page that holds several blocks (a link, tabs, a grid): the page title band is drawn at its top (the way a table card or a form panel takes it) and
 * everything of the page sits inside, so the page reads as a single panel. Blocks inside use the secondary card and `level="secondary"` tables (F-28).
 * `overflow-clip`, not `overflow-hidden` (as `FormPanel`): it clips the content to the rounded corners the same way but makes no scroll container, so the
 * sticky Save bar of a form inside the panel (Pledge, Survey Response) stays at the bottom of the window while the form is on screen (owner request 2026-12-07).
 */
export function PagePanel({ children, footer }: { children: ReactNode; /** The last part of the card, under the content: the Save and Cancel bar of a page (rule F-21: no action bar outside a card). */ footer?: ReactNode }) {
  return (
    <div className="overflow-clip rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="empty:hidden" />
      <CardLevelContext.Provider value="secondary"><div className="space-y-4 p-3 sm:p-4">{children}</div></CardLevelContext.Provider>
      {footer}
    </div>
  )
}
