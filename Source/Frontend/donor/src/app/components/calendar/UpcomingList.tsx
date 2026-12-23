import { cn } from '@app/utilities/cn'
import { longDate, MONTH_NAMES, parseIsoDate } from './calendarDates'
import { CALENDAR_TONE_DOT } from './calendarTones'
import type { AgendaItem } from './AgendaList'

export interface UpcomingListProps {
  /** Id of the panel (`pnlUpcoming`): an item is `{id}Item{itemId}`. */
  id: string
  title: string
  /** The next entries, soonest first; the page decides how many. */
  items: AgendaItem[]
  onItemClick?: (item: AgendaItem) => void
  emptyText?: string
}

/** What comes next: one short row per entry with its date block, title and time. */
export function UpcomingList({ id, title, items, onItemClick, emptyText = 'Nothing else scheduled.' }: UpcomingListProps) {
  return (
    <section id={id} aria-label={title} className="rounded-2xl border border-line bg-surface p-3 shadow-card">
      <h3 className="px-1 pb-2 text-sm font-semibold text-fg">{title}</h3>
      {items.length === 0 ? (
        <p className="px-1 py-2 text-sm text-fg-muted">{emptyText}</p>
      ) : (
        <ul className="flex flex-col gap-1">
          {items.map((item) => {
            const parts = parseIsoDate(item.date)
            return (
              <li key={item.id}>
                <button
                  id={`${id}Item${String(item.id)}`}
                  type="button"
                  aria-label={`${item.title}, ${longDate(item.date)}`}
                  onClick={() => { onItemClick?.(item) }}
                  className="flex w-full items-center gap-3 rounded-lg p-1.5 text-left transition-colors hover:bg-surface-muted focus-visible:outline-2 focus-visible:outline-ring"
                >
                  <span aria-hidden className="flex size-11 shrink-0 flex-col items-center justify-center rounded-lg bg-surface-muted">
                    <span className="text-[0.625rem] leading-3 font-semibold text-fg-subtle uppercase">{parts ? (MONTH_NAMES[parts.month - 1] ?? '').slice(0, 3) : ''}</span>
                    <span className="text-base leading-5 font-bold text-fg">{parts?.day}</span>
                  </span>
                  <span className="flex min-w-0 flex-1 flex-col">
                    <span className="truncate text-sm font-medium text-fg">{item.title}</span>
                    <span className="truncate text-xs text-fg-muted tabular-nums">{item.time}</span>
                  </span>
                  <span aria-hidden className={cn('size-2.5 shrink-0 rounded-full', CALENDAR_TONE_DOT[item.tone ?? 'primary'])} />
                </button>
              </li>
            )
          })}
        </ul>
      )}
    </section>
  )
}
