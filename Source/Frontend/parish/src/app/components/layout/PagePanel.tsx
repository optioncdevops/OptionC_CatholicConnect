import type { ReactNode } from 'react'
import { claimTitleSlot } from './pageHeaderSlot'

/**
 * The one panel of a page that holds several blocks (a link, tabs, a grid): the page title band is drawn at its top (the way a table card or a form panel takes it) and
 * everything of the page sits inside, so the page reads as a single panel. Blocks inside use the secondary card and `level="secondary"` tables (F-28).
 */
/**
 * Keeps the page title band at the top of the page when a form panel or table card further down would otherwise take it (the highest claimant wins): a page with
 * tabs whose tabs hold forms puts this above its tiles and tabs, so the title and its actions stay in the same place on every tab.
 */
export function PageTitleBar() {
  return <div ref={claimTitleSlot} className="overflow-hidden rounded-2xl border border-line bg-surface shadow-card empty:hidden dark:bg-surface-raised" />
}

export function PagePanel({ children, footer }: { children: ReactNode; /** The last part of the card, under the content: the Save and Cancel bar of a page (rule F-21: no action bar outside a card). */ footer?: ReactNode }) {
  return (
    <div className="overflow-hidden rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      {/* The title band ends with the same rule on every page (as a form panel's divider and a table card's title band, 2026-12-04). */}
      <div ref={claimTitleSlot} className="border-b border-line-strong empty:hidden" />
      <div className="space-y-4 p-3 sm:p-4">{children}</div>
      {footer}
    </div>
  )
}
