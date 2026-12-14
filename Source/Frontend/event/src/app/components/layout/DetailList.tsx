import type { ReactNode } from 'react'

/** One row of a `DetailList`. */
export interface DetailItem {
  /** Id of the value (`txtFamilyEmail`); also the row key, so give one when two rows can share a label. */
  id?: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows `-`, or hides the row in a `compact` list. */
  value?: ReactNode
  /** A second, muted line under the value (an age under a date of birth). */
  note?: ReactNode
}

export interface DetailListProps {
  /** Id of the list (`listDirectoryParish`). */
  id?: string
  items: readonly DetailItem[]
  /** A contact card (Address, Main Office, Email ...): label and value side by side without dividers, rows without a value left out. */
  compact?: boolean
}

const isEmpty = (value: ReactNode): boolean => value === undefined || value === null || value === ''

/**
 * Read-only details, the label on the left and the value on the right (the label goes over the value on a phone).
 * By default one row each with a divider between rows and `-` for an empty value; `compact` for a contact card that leaves empty rows out.
 * For a card of label and value pairs that reads down a list; `Fact` in a `Grid` is the denser alternative.
 */
export function DetailList({ id, items, compact = false }: DetailListProps) {
  if (compact) {
    return (
      <dl id={id} className="grid grid-cols-1 gap-x-6 gap-y-2.5 text-sm sm:grid-cols-[10rem_1fr]">
        {items.filter((item) => !isEmpty(item.value)).map((item) => (
          <div key={item.id ?? item.label} className="contents">
            <dt className="text-fg-muted">{item.label}</dt>
            <dd id={item.id} className="mb-1 font-medium break-words text-fg sm:mb-0">
              {item.value}
              {item.note && <span className="block text-xs font-normal text-fg-subtle">{item.note}</span>}
            </dd>
          </div>
        ))}
      </dl>
    )
  }
  return (
    <dl id={id} className="divide-y divide-line">
      {items.map((item) => (
        <div key={item.id ?? item.label} className="grid gap-x-4 gap-y-0.5 py-3 first:pt-0 last:pb-0 sm:grid-cols-[minmax(0,12rem)_minmax(0,1fr)]">
          <dt className="text-sm font-semibold text-fg">{item.label}</dt>
          <dd className="min-w-0 text-sm break-words text-fg-muted">
            <span id={item.id}>{isEmpty(item.value) ? '-' : item.value}</span>
            {item.note && <span className="block text-xs text-fg-subtle">{item.note}</span>}
          </dd>
        </div>
      ))}
    </dl>
  )
}
