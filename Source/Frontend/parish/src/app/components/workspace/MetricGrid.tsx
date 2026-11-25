import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

/** One compact figure of a metric grid: a label, an integer and, when the role may open the page, where it goes. */
export interface MetricItem {
  id: string
  label: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: it is drawn quiet. */
  zero?: boolean
  /** The page that lists these entries; no link when the menu does not show it. */
  to?: string
}

const CELL = 'flex items-baseline justify-between gap-3 bg-surface px-4 py-3'

/**
 * A group of related counts in one panel: label at the left, the integer at the right, hairlines between the items (two columns on a phone, three from a tablet up). An item with a
 * page is one link with a visible keyboard focus and an accessible name that says where it goes; the rest are plain text.
 */
export function MetricGrid({ id, items }: { id: string; items: readonly MetricItem[] }) {
  return (
    <ul id={id} className="grid grid-cols-2 gap-px overflow-hidden rounded-lg border border-line bg-line sm:grid-cols-3">
      {items.map((item) => {
        const content = (
          <>
            <span className="text-[0.9375rem] font-medium text-fg-muted">{item.label}</span>
            <span className={cn('font-sans text-xl font-semibold tabular-nums', item.zero ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
          </>
        )
        return (
          <li key={item.id} id={`${id}${item.id}`} className="bg-surface">
            {item.to ? (
              <Link to={item.to} aria-label={`${item.label}: ${item.value}. View all`} className={cn(CELL, 'hover:bg-surface-muted focus-visible:relative focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none')}>{content}</Link>
            ) : (
              <div className={CELL}>{content}</div>
            )}
          </li>
        )
      })}
    </ul>
  )
}
