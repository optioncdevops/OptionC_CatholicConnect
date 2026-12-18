import type { ReactNode } from 'react'

/** One entry of an agenda list. */
export interface AgendaItem {
  id: string
  title: string
  /** The three-letter month for the date column (`DEC`). */
  month: string
  /** The day number for the date column. */
  day: string
  /** The time line (the date and time). */
  when?: string
  /** The icon before the time line. */
  whenIcon?: ReactNode
  /** Where or for whom (the parent group). */
  where?: string
}

/**
 * An agenda: each entry is a compact date column (the month in small muted capitals over the day in a large figure, inside a neutral hairline square) beside the title, the time and the place, one entry under the other with a light hairline
 * between them. Titles fold, never truncate. Nothing reacts, because the entries are not links.
 */
export function AgendaList({ id, items }: { id: string; items: readonly AgendaItem[] }) {
  return (
    <ul id={id} className="flex flex-col divide-y divide-line/70">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`} className="flex min-w-0 items-center gap-4 py-3 first:pt-0 last:pb-0">
          <span className="flex size-12 shrink-0 flex-col items-center justify-center rounded-xl border border-line bg-surface text-fg dark:bg-surface-raised" aria-hidden>
            <span className="text-[0.625rem] leading-3 font-semibold tracking-wider text-fg-muted uppercase">{item.month}</span>
            <span className="font-sans text-lg leading-6 font-semibold tabular-nums">{item.day}</span>
          </span>
          <div className="min-w-0">
            <p className="text-[0.9375rem] leading-6 font-semibold break-words text-fg">{item.title}</p>
            {item.when ? <p className="flex items-center gap-1.5 text-[0.8125rem] leading-5 text-fg-muted">{item.whenIcon ? <span className="shrink-0 text-fg-subtle" aria-hidden>{item.whenIcon}</span> : null}{item.when}</p> : null}
            {item.where ? <p className="text-[0.8125rem] leading-5 break-words text-fg-subtle">{item.where}</p> : null}
          </div>
        </li>
      ))}
    </ul>
  )
}
