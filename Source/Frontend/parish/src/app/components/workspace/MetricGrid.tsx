import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { cn } from '@app/utilities/cn'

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

const TILE = 'group flex items-center gap-3 rounded-xl border border-line bg-surface px-4 py-3 dark:bg-surface-raised'

/**
 * A group of related counts as tiles (two columns on a phone, three from a tablet up): a soft icon tile, the label and the integer. A tile with a page is one link that lifts a violet border on hover, slides
 * a small arrow in, shows a visible keyboard focus and has an accessible name that says where it goes; the rest are plain tiles.
 */
export function MetricGrid({ id, items }: { id: string; items: readonly MetricItem[] }) {
  return (
    <ul id={id} className="grid grid-cols-2 gap-3 sm:grid-cols-3">
      {items.map((item) => {
        const content = (
          <>
            {item.icon ? <span className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-lg text-primary-600 dark:bg-primary-950 dark:text-primary-300" aria-hidden>{item.icon}</span> : null}
            <span className="min-w-0 flex-1 text-[0.9375rem] font-medium text-fg-muted">{item.label}</span>
            <span className={cn('font-sans text-xl font-semibold tabular-nums', item.zero ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
            {item.to ? <Icon as={ArrowRight} size="sm" className="text-fg-subtle transition-transform group-hover:translate-x-0.5 group-hover:text-primary-700 motion-reduce:transition-none" /> : null}
          </>
        )
        return (
          <li key={item.id} id={`${id}${item.id}`}>
            {item.to ? (
              <Link to={item.to} aria-label={`${item.label}: ${item.value}. View all`} className={cn(TILE, 'transition-[border-color,box-shadow] hover:border-primary-300 hover:shadow-card focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none motion-reduce:transition-none')}>{content}</Link>
            ) : (
              <div className={TILE}>{content}</div>
            )}
          </li>
        )
      })}
    </ul>
  )
}
