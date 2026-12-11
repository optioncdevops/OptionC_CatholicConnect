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
/** The dense form: the label and a small icon above, the figure large beneath, so the number carries the tile. */
const TILE_DENSE = 'group flex h-full flex-col gap-1 rounded-lg border border-line bg-surface px-3 py-2.5 dark:bg-surface-raised'

/**
 * A group of related counts as tiles (two columns on a phone, three from a tablet up): a soft icon tile, the label and the integer. A tile with a page is one link that lifts a violet border on hover, slides
 * a small arrow in, shows a visible keyboard focus and has an accessible name that says where it goes; the rest are plain tiles. The dense form puts the figure first (24 px, semibold, tabular) under a
 * small icon and label, two, three and four columns by width, seven in one row only from 1536 px, where each tile is still wide enough to read; every tile has the same width, so a short last row simply ends early.
 */
export function MetricGrid({ id, items, dense }: { id: string; items: readonly MetricItem[]; /** Figure-first tiles: four columns on a laptop, seven in one row on a very wide screen. */ dense?: boolean }) {
  return (
    <ul id={id} className={cn('grid gap-3', !dense && 'grid-cols-2', dense ? 'grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 2xl:grid-cols-7' : 'sm:grid-cols-3')}>
      {items.map((item) => {
        const content = dense ? (
          <>
            <span className="flex items-center gap-2">
              {item.icon ? <span className="flex shrink-0 items-center text-base text-primary-600 dark:text-primary-300" aria-hidden>{item.icon}</span> : null}
              <span className="min-w-0 flex-1 text-xs leading-4 font-medium text-fg-muted">{item.label}</span>
              {item.to ? <Icon as={ArrowRight} size="xs" className="text-fg-subtle transition-transform group-hover:translate-x-0.5 group-hover:text-primary-700 motion-reduce:transition-none" /> : null}
            </span>
            <span className={cn('font-sans text-2xl leading-8 font-semibold tabular-nums', item.zero ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
          </>
        ) : (
          <>
            {item.icon ? <span className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-lg text-primary-600 dark:bg-primary-950 dark:text-primary-300" aria-hidden>{item.icon}</span> : null}
            <span className="min-w-0 flex-1 text-[0.9375rem] font-medium text-fg-muted">{item.label}</span>
            <span className={cn('font-sans text-xl font-semibold tabular-nums', item.zero && !item.to ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
            {item.to ? <Icon as={ArrowRight} size="sm" className="text-fg-subtle transition-transform group-hover:translate-x-0.5 group-hover:text-primary-700 motion-reduce:transition-none" /> : null}
          </>
        )
        return (
          <li key={item.id} id={`${id}${item.id}`}>
            {item.to ? (
              <Link to={item.to} aria-label={`${item.label}: ${item.value}. View all`} className={cn(dense ? TILE_DENSE : TILE, 'transition-[border-color,box-shadow] hover:border-primary-300 hover:shadow-card focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none motion-reduce:transition-none')}>{content}</Link>
            ) : (
              <div className={dense ? TILE_DENSE : TILE}>{content}</div>
            )}
          </li>
        )
      })}
    </ul>
  )
}
