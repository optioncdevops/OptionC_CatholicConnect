import type { ReactNode } from 'react'

export interface DetailItem {
  /** Id of the value (`txtFamilyEmail`); also the row key, so give one when two rows can share a label. */
  id?: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows `-`. */
  value?: ReactNode
  /** A second, muted line under the value (an age under a date of birth). */
  note?: ReactNode
}

export interface DetailListProps {
  items: DetailItem[]
}

/**
 * Read-only details as rows in a card: the label on the left, the value on the right, a divider between rows (the label goes over the value on a phone).
 * For a card of label and value pairs that reads down a list; `Fact` in a `Grid` is the denser alternative.
 */
export function DetailList({ items }: DetailListProps) {
  return (
    <dl className="divide-y divide-line">
      {items.map((item) => (
        <div key={item.id ?? item.label} className="grid gap-x-4 gap-y-0.5 py-3 first:pt-0 last:pb-0 sm:grid-cols-[minmax(0,12rem)_minmax(0,1fr)]">
          <dt className="text-sm font-semibold text-fg">{item.label}</dt>
          <dd className="min-w-0 text-sm break-words text-fg-muted">
            <span id={item.id}>{item.value === undefined || item.value === null || item.value === '' ? '-' : item.value}</span>
            {item.note && <span className="block text-xs text-fg-subtle">{item.note}</span>}
          </dd>
        </div>
      ))}
    </dl>
  )
}
