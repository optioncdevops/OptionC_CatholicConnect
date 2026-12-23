import type { ReactNode } from 'react'
import { MetricBar, MetricCell } from '../layout/MetricBar'

/** One count of a count tile grid: an icon, the label, the integer and, when the role may open the page, where it goes. */
export interface CountTileItem {
  id: string
  label: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: drawn quiet. */
  zero?: boolean
  icon: ReactNode
  /** The list page; a plain tile (no link, no hover) when the menu does not show it. */
  to?: string
}

/** How many equal columns the tiles take from a wide screen up (and from a tablet): the grid never leaves an uneven last row. */
export type CountTileColumns = 3 | 4 | 5 | 6

/** A set of counts drawn in the shared `MetricBar`; a count with a page is one link to it. The bar chooses its own columns, so `columns` and `neutral` no longer change the look. */
export function CountTileGrid({ id, items }: { id: string; items: readonly CountTileItem[]; columns?: CountTileColumns; neutral?: boolean }) {
  return (
    <MetricBar id={id}>
      {items.map((item) => <MetricCell key={item.id} id={`${id}${item.id}`} label={item.label} value={item.value} muted={item.zero} icon={item.icon} to={item.to} />)}
    </MetricBar>
  )
}
