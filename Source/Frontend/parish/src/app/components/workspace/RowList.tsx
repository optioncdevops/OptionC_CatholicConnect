import type { ReactNode } from 'react'
import { Badge } from '@app/components/ui'
import { cn } from '@app/utilities/cn'

/** One line of a row list: a main text, an optional second line and an optional badge. */
export interface RowListItem {
  id: string
  primary: string
  secondary?: string
  /** An avatar or icon before the text. */
  leading?: ReactNode
  badge?: ReactNode
  /** A link or button at the right of the row (View). */
  action?: ReactNode
  /** A short muted text at the top right (a date); shown only on a selectable row. */
  meta?: ReactNode
  /** Makes the whole row a button (an inbox): called when it is clicked. */
  onSelect?: () => void
  /** Marks the selectable row that is open. */
  selected?: boolean
  /** Shows the main text in bold (an unread conversation). */
  emphasis?: boolean
}

/** A short list inside a card: a main text and a muted second line per row, an optional neutral badge and action at the right, one hairline between rows. A row with `onSelect` is one button (an inbox row) with its `meta` at the top right. */
export function RowList({ id, items }: { id: string; items: readonly RowListItem[] }) {
  return (
    <ul>
      {items.map((item) => item.onSelect
        ? (
          <li key={item.id} className="border-t border-line first:border-t-0">
            <button
              type="button"
              id={`${id}${item.id}`}
              aria-current={item.selected || undefined}
              onClick={item.onSelect}
              className={cn('flex w-full items-start gap-3 px-3 py-3 text-left transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80', item.selected && 'bg-surface-muted')}
            >
              {item.leading}
              <span className="min-w-0 flex-1">
                <span className="flex items-center justify-between gap-2">
                  <span className={cn('truncate text-base text-fg', item.emphasis ? 'font-semibold' : 'font-medium')}>{item.primary}</span>
                  {item.meta || item.emphasis ? <span className="flex shrink-0 items-center gap-1.5 text-xs text-fg-muted">{item.emphasis ? <span className="size-2 rounded-full bg-primary" aria-label="Unread" /> : null}{item.meta}</span> : null}
                </span>
                {item.secondary ? <span className={cn('block truncate text-sm', item.emphasis ? 'font-medium text-fg' : 'text-fg-muted')}>{item.secondary}</span> : null}
              </span>
            </button>
          </li>
        )
        : (
          <li key={item.id} id={`${id}${item.id}`} className="flex items-center justify-between gap-3 border-t border-line py-2.5 first:border-t-0 first:pt-0 last:pb-0">
            <span className="flex min-w-0 items-center gap-3">
              {item.leading}
              <span className="min-w-0">
                <span className="block text-base font-medium text-fg">{item.primary}</span>
                {item.secondary ? <span className="block text-sm text-fg-muted">{item.secondary}</span> : null}
              </span>
            </span>
            {item.badge || item.action ? (
              <span className="flex shrink-0 items-center gap-2">
                {item.badge ? <Badge tone="neutral">{item.badge}</Badge> : null}
                {item.action}
              </span>
            ) : null}
          </li>
        ))}
    </ul>
  )
}
