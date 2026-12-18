import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** One label and value of a definition grid. */
export interface DefinitionItem {
  /** Id of the value (`txtParish360Patron`). */
  id: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows a quiet dash. */
  value?: ReactNode
}

/**
 * Label and value pairs in two columns (one on a phone; three from a large screen when `columns` is 3): the label small and muted, the value a step larger and medium weight, both left-aligned, with an even row gap and no lines. A long value (an e-mail address) folds inside its column;
 * a missing value shows a quiet dash, the same as every other read-only page.
 */
export function DefinitionGrid({ items, columns = 2 }: { items: readonly DefinitionItem[]; /** Columns from a tablet up: 2 (default) or 3 for a wide card. */ columns?: 2 | 3 }) {
  return (
    <dl className={cn('grid grid-cols-1 gap-x-6 gap-y-4 sm:grid-cols-2', columns === 3 && 'lg:grid-cols-3')}>
      {items.map((item) => {
        const empty = item.value === undefined || item.value === null || item.value === ''
        return (
          <div key={item.id} className="flex min-w-0 flex-col gap-0.5">
            <dt className="text-xs font-medium text-fg-muted">{item.label}</dt>
            <dd id={item.id} className={cn('text-[0.9375rem] leading-6 font-medium [overflow-wrap:anywhere]', empty ? 'text-fg-subtle' : 'text-fg')}>{empty ? '-' : item.value}</dd>
          </div>
        )
      })}
    </dl>
  )
}
