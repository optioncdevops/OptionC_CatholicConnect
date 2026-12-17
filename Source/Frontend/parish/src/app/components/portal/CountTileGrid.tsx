import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { cn } from '@app/utilities/cn'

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

const COLUMNS: Record<CountTileColumns, string> = {
  3: 'sm:grid-cols-3',
  4: 'sm:grid-cols-2 xl:grid-cols-4',
  5: 'sm:grid-cols-5',
  6: 'grid-cols-2 sm:grid-cols-3 xl:grid-cols-6',
}

const TILE = 'group flex h-full min-h-40 flex-col items-center justify-between gap-2 rounded-xl border border-line bg-surface p-3 text-center lg:p-4 dark:bg-surface-raised'

/**
 * Equal-width count tiles for a set of five: one column on a phone and five in one row from a small screen up, so the tiles are always the same width. Each tile is centred: a soft theme icon tile, a large tabular figure, the label and, when
 * the role may open the page, a visible "View All" line with an arrow, so it is plain the tile leads somewhere. A linked tile is one link (border and surface take the theme colour on hover, the arrow slides, keyboard focus draws a ring, the accessible
 * name says where it goes); a tile without a page stays still and has no link line.
 */
export function CountTileGrid({ id, items, columns = 5, neutral }: { id: string; items: readonly CountTileItem[]; /** Equal columns of the grid (default five); a phone is one column, or two for six. */ columns?: CountTileColumns; /** A neutral icon tile (grey) instead of the soft theme tint. */ neutral?: boolean }) {
  return (
    <ul id={id} className={cn('grid gap-3', columns === 6 ? '' : 'grid-cols-1', COLUMNS[columns])}>
      {items.map((item) => {
        const content = (
          <>
            <span className={cn('flex size-10 items-center justify-center rounded-xl text-lg transition-colors', neutral ? 'bg-surface-muted text-fg-muted group-hover:bg-line/60' : 'bg-primary-50 text-primary-600 group-hover:bg-primary-100 dark:bg-primary-500/15 dark:text-primary-300')} aria-hidden>{item.icon}</span>
            <span className="flex flex-col items-center">
              <span className={cn('font-sans text-3xl leading-9 font-semibold tracking-tight tabular-nums', item.zero ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
              <span className="text-sm font-medium text-fg">{item.label}</span>
            </span>
            <span className={cn('flex items-center gap-1 text-xs font-medium text-primary-700 dark:text-primary-300', item.to ? '' : 'invisible')} aria-hidden>
              View All
              <Icon as={ArrowRight} size="xs" className="transition-transform group-hover:translate-x-0.5 motion-reduce:transition-none" />
            </span>
          </>
        )
        return (
          <li key={item.id} id={`${id}${item.id}`}>
            {item.to ? (
              <Link to={item.to} aria-label={`${item.label}: ${item.value}. View all`} className={cn(TILE, 'transition-[border-color,background-color,box-shadow] hover:border-primary-300 hover:bg-primary-50/40 hover:shadow-card focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none motion-reduce:transition-none dark:hover:bg-primary-500/10')}>{content}</Link>
            ) : (
              <div className={TILE}>{content}</div>
            )}
          </li>
        )
      })}
    </ul>
  )
}
