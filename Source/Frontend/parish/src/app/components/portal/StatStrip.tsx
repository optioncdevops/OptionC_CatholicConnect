import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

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

/**
 * A single row of compact figures for the top of a page, each a button (icon tile, the figure and its label side by side), so five counts take one slim line instead of a card
 * of tall tiles: two columns on a phone, three on a tablet, one row from a wide screen. The figure that matches `activeId` carries the theme tint.
 */
export function StatStrip({ id, items, activeId }: { id: string; items: readonly StatStripItem[]; activeId?: string }) {
  return (
    <ul id={id} className="grid grid-cols-2 gap-3 sm:grid-cols-3 xl:grid-cols-5">
      {items.map((item) => (
        <li key={item.id} className="min-w-0">
          <button
            id={item.id}
            type="button"
            onClick={item.onSelect}
            className={cn(
              'group flex w-full min-w-0 items-center gap-3 rounded-xl border px-3.5 py-2.5 text-left transition-colors focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none motion-reduce:transition-none',
              item.id === activeId
                ? 'border-primary-200 bg-primary-50/70 dark:border-primary-500/40 dark:bg-primary-500/10'
                : 'border-line bg-surface hover:border-primary-300 hover:bg-primary-50/40 dark:bg-surface-raised dark:hover:bg-primary-500/10',
            )}
          >
            <span className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-primary-50 text-lg text-primary-600 dark:bg-primary-500/15 dark:text-primary-300" aria-hidden>{item.icon}</span>
            <span className="flex min-w-0 flex-col">
              <span className={cn('font-sans text-2xl leading-7 font-semibold tracking-tight tabular-nums', item.zero ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
              <span className="truncate text-[0.8125rem] leading-4 text-fg-muted">{item.label}</span>
            </span>
          </button>
        </li>
      ))}
    </ul>
  )
}
