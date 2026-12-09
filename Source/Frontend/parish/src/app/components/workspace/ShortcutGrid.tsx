import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

/** One shortcut of a shortcut grid: an icon, a label and the page it opens. */
export interface ShortcutItem {
  id: string
  label: string
  /** The outline icon, drawn in the theme colour. */
  icon: ReactNode
  /** The page the shortcut opens. */
  to: string
}

/**
 * A grid of shortcuts: each one a quiet, bordered tile on the neutral surface with a theme-coloured icon and a readable label, at least 44 px high. Hover lifts a violet border and a faint wash, keyboard
 * focus draws a visible ring, and the tile is one link, so it works with the keyboard and a screen reader. Two columns on a phone, three on a tablet, six from a laptop (fewer when there are fewer).
 */
export function ShortcutGrid({ id, items }: { id: string; items: readonly ShortcutItem[] }) {
  return (
    <ul id={id} className="grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-6">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`}>
          <Link
            to={item.to}
            className={cn(
              'group flex min-h-11 items-center gap-2.5 rounded-lg border border-line bg-surface px-3 py-2 text-sm font-medium text-fg transition-colors dark:bg-surface-raised',
              'hover:border-primary-300 hover:bg-primary-50/60 dark:hover:bg-primary-900/30',
              'focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none motion-reduce:transition-none',
            )}
          >
            <span className="flex shrink-0 items-center justify-center text-base text-primary-600 dark:text-primary-300" aria-hidden>{item.icon}</span>
            <span className="min-w-0 flex-1 leading-4">{item.label}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
