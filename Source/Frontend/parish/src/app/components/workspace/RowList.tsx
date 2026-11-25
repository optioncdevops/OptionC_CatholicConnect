import type { ReactNode } from 'react'
import { Badge } from '@app/components/ui'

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
}

/** A short list inside a card: a main text and a muted second line per row, an optional neutral badge and action at the right, one hairline between rows. */
export function RowList({ id, items }: { id: string; items: readonly RowListItem[] }) {
  return (
    <ul>
      {items.map((item) => (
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
