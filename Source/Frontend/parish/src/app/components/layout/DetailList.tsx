import type { ReactNode } from 'react'

/** One row of a `DetailList`. */
export interface DetailListItem {
  /** Id of the value (`txtParishAddress`). */
  id: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) hides the row. */
  value?: ReactNode
}

/** Label and value side by side, one row each (a contact card: Address, Main Office, Email ...); rows without a value are left out. Stacks on a phone. */
export function DetailList({ id, items }: { id?: string; items: readonly DetailListItem[] }) {
  const shown = items.filter((item) => item.value !== undefined && item.value !== null && item.value !== '')
  return (
    <dl id={id} className="grid grid-cols-1 gap-x-6 gap-y-2.5 text-sm sm:grid-cols-[10rem_1fr]">
      {shown.map((item) => (
        <div key={item.id} className="contents">
          <dt className="text-fg-muted">{item.label}</dt>
          <dd id={item.id} className="mb-1 font-medium break-words text-fg sm:mb-0">{item.value}</dd>
        </div>
      ))}
    </dl>
  )
}
