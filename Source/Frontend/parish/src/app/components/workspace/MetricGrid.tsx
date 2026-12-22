import type { ReactNode } from 'react'
import { MetricBar, MetricCell } from '../layout/MetricBar'

/** One compact figure of a metric grid: an icon, a label, an integer and, when the role may open the page, where it goes. */
export interface MetricItem {
  id: string
  label: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: it is drawn quiet. */
  zero?: boolean
  /** An outline icon on a soft tile before the label. */
  icon?: ReactNode
  /** The page that lists these entries; no link when the menu does not show it. */
  to?: string
}

/** A group of related counts drawn in the shared `MetricBar`; a count with a page is one link to it. The bar chooses its own columns, so `dense` no longer changes the look. */
export function MetricGrid({ id, items }: { id: string; items: readonly MetricItem[]; dense?: boolean }) {
  return (
    <MetricBar id={id}>
      {items.map((entry) => <MetricCell key={entry.id} id={`${id}${entry.id}`} label={entry.label} value={entry.value} muted={entry.zero} icon={entry.icon} to={entry.to} />)}
    </MetricBar>
  )
}
