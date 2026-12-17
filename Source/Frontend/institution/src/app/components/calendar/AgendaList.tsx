import { useMemo } from 'react'
import { cn } from '@app/utilities/cn'
import { EmptyState } from '../ui/EmptyState'
import { Skeleton } from '../ui/Skeleton'
import { formatIsoDate, longDate } from './calendarDates'
import { CALENDAR_TONE_DOT, type CalendarTone } from './calendarTones'

export interface AgendaItem {
  id: string | number
  /** The day the item is listed under, 'yyyy-MM-dd'. */
  date: string
  /** The time text shown before the title ("18:00 - 20:00", "All Day"). */
  time?: string
  title: string
  /** A second line (the place, the group, the kind). */
  subtitle?: string
  /** A short label on the right (the kind of the item). */
  label?: string
  tone?: CalendarTone
}

export interface AgendaListProps {
  /** Id of the list (`tblAgenda`): a day is `{id}Day{yyyy-MM-dd}`, an item `{id}Item{itemId}`. */
  id?: string
  /** The items, in the order they are listed within a day; the days are sorted. */
  items: AgendaItem[]
  onItemClick?: (item: AgendaItem) => void
  /** Shows skeletons while the items load. */
  loading?: boolean
  /** The title shown when there is no item. */
  emptyTitle?: string
  /** Leaves the day headings out: the list of one day in a dialog whose title already names that day. */
  hideDayHeadings?: boolean
}

/**
 * The list view of a calendar: the items grouped by day under a day heading (today marked), each with its colour dot, time, title and second line. It holds no
 * state: the page owns the items (usually the same ones as its month view).
 */
export function AgendaList({ id, items, onItemClick, loading, emptyTitle = 'Nothing Scheduled', hideDayHeadings = false }: AgendaListProps) {
  const days = useMemo(() => {
    const byDay = new Map<string, AgendaItem[]>()
    for (const item of items) {
      const list = byDay.get(item.date)
      if (list) list.push(item)
      else byDay.set(item.date, [item])
    }
    return [...byDay.entries()].sort(([a], [b]) => a.localeCompare(b))
  }, [items])
  const today = formatIsoDate(new Date())

  if (loading) {
    return (
      <div id={id} aria-busy className="flex flex-col gap-3 rounded-xl border border-line bg-surface p-4 shadow-card">
        <Skeleton height="sm" width="full" />
        <Skeleton height="sm" width="full" />
        <Skeleton height="sm" width="full" />
      </div>
    )
  }

  if (days.length === 0) {
    return (
      <div id={id} className="rounded-xl border border-line bg-surface shadow-card">
        <EmptyState title={emptyTitle} />
      </div>
    )
  }

  return (
    <div id={id} className="overflow-hidden rounded-xl border border-line bg-surface shadow-card">
      {days.map(([day, list]) => (
        <section key={day} id={id ? `${id}Day${day}` : undefined} aria-label={longDate(day)} className="border-b border-line last:border-b-0">
          {!hideDayHeadings && (
            <h3 className={cn('flex items-center gap-2 bg-surface-muted px-4 py-2 text-sm font-semibold', day === today ? 'text-primary-700 dark:text-primary-300' : 'text-fg')}>
              {longDate(day)}
              {day === today && <span className="rounded-full bg-primary-600 px-2 py-0.5 text-xs font-medium text-white">Today</span>}
            </h3>
          )}
          <ul className="divide-y divide-line">
            {list.map((item) => (
              <li key={item.id}>
                <button
                  id={id ? `${id}Item${String(item.id)}` : undefined}
                  type="button"
                  onClick={() => { onItemClick?.(item) }}
                  className="flex w-full items-start gap-3 px-4 py-2.5 text-left transition-colors hover:bg-surface-muted focus-visible:bg-surface-muted focus-visible:outline-none"
                >
                  <span aria-hidden className={cn('mt-1.5 size-2.5 shrink-0 rounded-full', CALENDAR_TONE_DOT[item.tone ?? 'primary'])} />
                  <span className="w-28 shrink-0 sm:w-40 text-sm text-fg-muted tabular-nums">{item.time}</span>
                  <span className="flex min-w-0 flex-1 flex-col">
                    <span className="truncate text-sm font-medium text-fg">{item.title}</span>
                    {item.subtitle && <span className="truncate text-xs text-fg-muted">{item.subtitle}</span>}
                  </span>
                  {item.label && <span className="hidden shrink-0 text-xs text-fg-subtle sm:inline">{item.label}</span>}
                </button>
              </li>
            ))}
          </ul>
        </section>
      ))}
    </div>
  )
}
