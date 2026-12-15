import type { ReactNode } from 'react'

/** One reading of a reading list. */
export interface ReadingListItem {
  id: string
  /** The kind (`First Reading`). */
  label: string
  /** The scripture reference (`Zephaniah 3:1-2, 9-13`). */
  reference: string
  /** A short line of the text, when there is one. */
  excerpt?: string
  /** The action that opens the whole reading. */
  action?: ReactNode
}

/** Editorial reading rows: a small label, the scripture reference in a larger weight, an optional one-line excerpt and the action at the end, with a subtle hairline between rows (no table, no boxes). */
export function ReadingList({ id, items }: { id: string; items: readonly ReadingListItem[] }) {
  return (
    <ul id={id} className="flex flex-col divide-y divide-line/70">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1 py-3 first:pt-0 last:pb-0">
          <div className="min-w-0 flex-1">
            <p className="text-xs font-semibold tracking-wide text-fg-muted uppercase">{item.label}</p>
            <p className="text-base leading-6 font-semibold text-fg">{item.reference}</p>
            {item.excerpt ? <p className="text-sm leading-6 text-fg-muted">{item.excerpt}</p> : null}
          </div>
          {item.action}
        </li>
      ))}
    </ul>
  )
}
