import type { ReactNode } from 'react'
import { FigureBand } from './FigureBand'

/** One figure of a `StatStrip`. */
export interface StatStripItem {
  /** Id of the figure (`cardUnreadMessages`). */
  id: string
  label: string
  /** The figure as text. */
  value: string
  /** An outline icon, drawn on a soft theme tile. */
  icon: ReactNode
  /** The figure is zero: drawn quiet. */
  zero?: boolean
  /** What the figure opens (its tab); the whole figure is the button. */
  onSelect: () => void
}

/** The figures of a page as buttons that open their tab: the shared `FigureBand`, with the figure that matches `activeId` tinted. */
export function StatStrip({ id, items, activeId }: { id: string; items: readonly StatStripItem[]; activeId?: string }) {
  return <FigureBand id={id} items={items} activeId={activeId} />
}
