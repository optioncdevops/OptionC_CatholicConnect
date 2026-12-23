import type { ReactNode } from 'react'
import { formatIsoDate, longDate, MONTH_NAMES, parseIsoDate } from './calendarDates'
import { CALENDAR_TONE_CLASS } from './calendarTones'
import type { AgendaItem } from './AgendaList'
import { cn } from '@app/utilities/cn'

export interface DaySpotlightProps {
  /** Id of the panel (`pnlDay`): an item is `{id}Item{itemId}`. */
  id: string
  /** The selected day, 'yyyy-MM-dd'. */
  date: string
  /** The entries of that day, in the order they are listed. */
  items: AgendaItem[]
  onItemClick?: (item: AgendaItem) => void
  /** The text shown when the day has no entry. */
  emptyText?: string
  /** A button under the list (add an entry on this day). */
  action?: ReactNode
}

/** The selected day of a calendar: a large date on a theme band, then its entries as colour cards. */
export function DaySpotlight({ id, date, items, onItemClick, emptyText = 'Nothing scheduled on this day.', action }: DaySpotlightProps) {
  const parts = parseIsoDate(date)
  const weekday = longDate(date).split(',')[0]
  const isToday = date === formatIsoDate(new Date())

  return (
    <section id={id} aria-label={longDate(date)} aria-live="polite" className="overflow-hidden rounded-2xl border border-line bg-surface shadow-card">
      <header className="flex items-center gap-3 bg-primary-600 px-4 py-4 text-white">
        <span className="text-5xl leading-none font-bold tabular-nums">{parts?.day}</span>
        <span className="flex min-w-0 flex-col">
          <span className="text-base font-semibold">{weekday}</span>
          <span className="text-sm opacity-85">{parts ? `${MONTH_NAMES[parts.month - 1] ?? ''} ${String(parts.year)}` : ''}</span>
        </span>
        {isToday && <span className="ml-auto rounded-full bg-white/20 px-2.5 py-0.5 text-xs font-semibold">Today</span>}
      </header>
      <div className="flex flex-col gap-2 p-3">
        {items.length === 0 ? (
          <p className="px-1 py-3 text-sm text-fg-muted">{emptyText}</p>
        ) : (
          <ul className="flex max-h-80 flex-col gap-2 overflow-y-auto">
            {items.map((item) => (
              <li key={item.id}>
                <button
                  id={`${id}Item${String(item.id)}`}
                  type="button"
                  onClick={() => { onItemClick?.(item) }}
                  className={cn('flex w-full flex-col rounded-lg px-3 py-2 text-left ring-1 ring-inset transition-opacity hover:opacity-80 focus-visible:outline-2 focus-visible:outline-ring', CALENDAR_TONE_CLASS[item.tone ?? 'primary'])}
                >
                  <span className="text-xs font-medium tabular-nums">{item.time}</span>
                  <span className="truncate text-sm font-semibold text-fg">{item.title}</span>
                  {(item.subtitle ?? item.label) && <span className="truncate text-xs text-fg-muted">{item.subtitle ?? item.label}</span>}
                </button>
              </li>
            ))}
          </ul>
        )}
        {action}
      </div>
    </section>
  )
}
