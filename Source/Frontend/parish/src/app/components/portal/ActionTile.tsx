import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

/** One tile of an action tile grid. */
export interface ActionTileItem {
  id: string
  label: string
  /** The outline icon, drawn in the theme colour on a soft tile. */
  icon: ReactNode
  /** The page the tile opens. */
  to: string
}

/**
 * A grid of shortcut tiles set straight on the page (no card around them): each a rounded link with a subtle border, a soft theme-tinted icon tile and a readable label, all the same size (at least 96 px high). Hover tints the border and
 * brightens the icon tile, keyboard focus draws a ring. Two columns on a phone, four from a tablet, five from a wide desktop (a tile is never narrower than about 200 px there).
 */
export function ActionTileGrid({ id, items }: { id: string; items: readonly ActionTileItem[] }) {
  return (
    <ul id={id} className="grid grid-cols-2 gap-3 sm:grid-cols-4 2xl:grid-cols-8">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`}>
          <Link
            to={item.to}
            className={cn(
              'group flex h-full min-h-24 flex-col items-center justify-center gap-2 rounded-2xl border border-line bg-surface px-3 py-4 text-center text-sm font-semibold text-fg transition-colors',
              'hover:border-primary-300 hover:bg-primary-50/50 hover:text-primary-800 dark:hover:bg-primary-500/10 dark:hover:text-primary-200',
              'focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none motion-reduce:transition-none',
            )}
          >
            <span className="flex size-10 items-center justify-center rounded-xl bg-primary-50 text-xl text-primary-600 transition-colors group-hover:bg-primary-100 dark:bg-primary-500/15 dark:text-primary-300 dark:group-hover:bg-primary-500/25" aria-hidden>{item.icon}</span>
            <span className="leading-5">{item.label}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}

/**
 * A wrapping row of compact pill shortcuts set straight on the page (no card): a theme-tinted round icon and a short label in a fully rounded link, at least 40 px high. Hover tints the pill, keyboard focus draws a ring. The row wraps to as
 * many lines as the width needs; the list is named for assistive technology with `label` (no visible heading).
 */
export function ActionPillList({ id, label, items }: { id: string; label: string; items: readonly ActionTileItem[] }) {
  return (
    <ul id={id} aria-label={label} className="flex flex-wrap gap-2">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`}>
          <Link
            to={item.to}
            className={cn(
              'group inline-flex min-h-10 items-center gap-2 rounded-full border border-line bg-surface py-1 pr-4 pl-1.5 text-sm font-semibold text-fg transition-colors',
              'hover:border-primary-300 hover:bg-primary-50 hover:text-primary-800 dark:hover:bg-primary-500/10 dark:hover:text-primary-200',
              'focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none motion-reduce:transition-none',
            )}
          >
            <span className="flex size-7 items-center justify-center rounded-full bg-primary-50 text-base text-primary-600 transition-colors group-hover:bg-primary-100 dark:bg-primary-500/15 dark:text-primary-300" aria-hidden>{item.icon}</span>
            <span>{item.label}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
