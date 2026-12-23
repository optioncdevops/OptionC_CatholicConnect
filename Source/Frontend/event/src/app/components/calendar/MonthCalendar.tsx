import { Fragment, useMemo, type ReactNode } from 'react'
import { CalendarDays, ChevronLeft, ChevronRight } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { Button } from '../ui/Button'
import { HoverCard } from '../ui/HoverCard'
import { Icon } from '../ui/Icon'
import { IconButton } from '../ui/IconButton'
import { Skeleton } from '../ui/Skeleton'
import { addMonths, buildMonthGrid, formatIsoDate, groupByDate, longDate, monthTitle, weekdayNames, type WeekStart } from './calendarDates'
import { CALENDAR_TONE_CLASS, type CalendarTone } from './calendarTones'

export interface CalendarEvent {
  id: string | number
  /** The day of the event, 'yyyy-MM-dd'. */
  date: string
  title: string
  tone?: CalendarTone
  /** For one day of a multi-day event: where the day sits in the event. The days join into one bar and the title shows on the first day and on the first day of each week. */
  span?: 'start' | 'middle' | 'end'
  /** Ties the days of one event together (the event id): the name drawn on a labelled day then runs along the bar to the end of the week row instead of being cut at the day. */
  group?: string | number
}

export interface MonthCalendarProps {
  /** Id of the calendar (`calEvents`): the buttons are `{id}Previous`, `{id}Today` and `{id}Next`, a day `{id}Day{yyyy-MM-dd}`, an event `{id}Event{eventId}` and a "+N More" button `{id}More{yyyy-MM-dd}`. */
  id?: string
  /** Any day of the month to show. */
  month: Date
  /** Called with the first day of the month the user moved to (Previous Month, Next Month, Today). */
  onMonthChange: (month: Date) => void
  events: CalendarEvent[]
  onEventClick?: (event: CalendarEvent) => void
  /** The details card of an event: shown in a `HoverCard` when the pointer rests on the event (or it gets keyboard focus); nothing opens when it is not given. */
  renderEventHover?: (event: CalendarEvent) => ReactNode
  /** Called with 'yyyy-MM-dd' when a day number or a "+N More" button is clicked. */
  onDayClick?: (isoDate: string) => void
  /** Shows skeletons in place of the events while the month loads. */
  loading?: boolean
  /** 0 is Sunday (default), 1 is Monday. */
  weekStartsOn?: WeekStart
  /** Events shown in a day before "+N More" (default 2). */
  maxEventsPerDay?: number
  /** Draws the calendar without its own card (no shadow, no white surface), a thin outline only: for a calendar inside a card of the page. */
  embedded?: boolean
  /** The selected day, 'yyyy-MM-dd': its cell is highlighted and a click anywhere on a cell calls `onDayClick`. */
  selectedDate?: string
  /** Leaves out the month title and the month buttons: the page draws its own. */
  hideHeader?: boolean
  className?: string
}

/** The shape of one day of a multi-day event: square on the side that joins the next or the previous day, pulled over the cell padding so the days read as one bar. */
const SPAN: Record<'start' | 'middle' | 'end', string> = {
  start: 'rounded-r-none -mr-1.5 w-[calc(100%+0.375rem)]',
  middle: 'rounded-none -mx-1.5 w-[calc(100%+0.75rem)]',
  end: 'rounded-l-none -ml-1.5 w-[calc(100%+0.375rem)]',
}

/**
 * A month grid with events. It holds no state: the page owns the shown month and the events (loaded for that month) and
 * reacts to `onMonthChange`, `onEventClick` and `onDayClick`. Dates are plain 'yyyy-MM-dd' text, never shifted by a time zone.
 */
export function MonthCalendar({ id, month, onMonthChange, events, onEventClick, renderEventHover, onDayClick, loading, weekStartsOn = 0, maxEventsPerDay = 2, embedded = false, selectedDate, hideHeader = false, className }: MonthCalendarProps) {
  const year = month.getFullYear()
  const monthIndex = month.getMonth()
  const grid = useMemo(() => buildMonthGrid(new Date(year, monthIndex, 1), weekStartsOn), [year, monthIndex, weekStartsOn])
  const byDay = useMemo(() => groupByDate(events, grid), [events, grid])
  const names = weekdayNames(weekStartsOn)
  const now = new Date()
  const today = formatIsoDate(now)
  const limit = Math.max(1, maxEventsPerDay)

  return (
    <div id={id} className={cn(embedded ? 'overflow-hidden rounded-lg border border-line' : 'rounded-xl border border-line bg-surface shadow-card', className)}>
      {!hideHeader && (
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-line px-4 py-3">
          <h3 aria-live="polite" className="text-base font-semibold text-fg">{monthTitle(month)}</h3>
          <div className="flex items-center gap-1">
            <IconButton id={id ? `${id}Previous` : undefined} size="sm" label="Previous Month" icon={<Icon as={ChevronLeft} />} onClick={() => { onMonthChange(addMonths(month, -1)) }} />
            <Button id={id ? `${id}Today` : undefined} size="sm" startIcon={<CalendarDays className="size-4" />} variant="outline" onClick={() => { onMonthChange(new Date(now.getFullYear(), now.getMonth(), 1)) }}>Today</Button>
            <IconButton id={id ? `${id}Next` : undefined} size="sm" label="Next Month" icon={<Icon as={ChevronRight} />} onClick={() => { onMonthChange(addMonths(month, 1)) }} />
          </div>
        </div>
      )}
      <div role="grid" aria-label={monthTitle(month)} aria-busy={loading ? true : undefined} className="overflow-x-auto">
        <div className="min-w-[42rem]">
          <div role="row" className="grid grid-cols-7 border-b border-line bg-surface-muted">
            {names.map((name) => (
              <div key={name} role="columnheader" aria-label={name} className="px-2 py-2 text-center text-xs font-medium tracking-wide text-fg-subtle uppercase">{name.slice(0, 3)}</div>
            ))}
          </div>
          {grid.map((week) => {
            /** How many days of this row, from the day at `from` on, the event of `group` covers without a break. */
            const runInWeek = (group: string | number, from: number) => {
              let run = 1
              while (from + run < week.length && (byDay.get(week[from + run]?.iso ?? '') ?? []).some((item) => item.group === group)) run += 1
              return run
            }
            return (
            <div key={week[0]?.iso} role="row" className="grid grid-cols-7">
              {week.map((day, dayIndex) => {
                const items = byDay.get(day.iso) ?? []
                const shown = items.slice(0, limit)
                const hidden = items.length - shown.length
                const isToday = day.iso === today
                const numberStyle = cn(
                  'inline-flex size-7 items-center justify-center rounded-full text-sm transition-colors',
                  isToday ? 'bg-primary-600 font-semibold text-white' : day.inMonth ? 'font-medium text-fg' : 'text-fg-subtle',
                )
                return (
                  <div
                    key={day.iso}
                    role="gridcell"
                    aria-current={isToday ? 'date' : undefined}
                    aria-selected={selectedDate === undefined ? undefined : day.iso === selectedDate}
                    onClick={selectedDate === undefined ? undefined : (event) => { if (!(event.target as HTMLElement).closest('button')) onDayClick?.(day.iso) }}
                    className={cn('flex min-h-28 min-w-0 flex-col gap-1 border-r border-b border-line p-1.5 last:border-r-0', !day.inMonth && 'bg-surface-muted/50', selectedDate !== undefined && 'cursor-pointer transition-colors hover:bg-surface-muted', day.iso === selectedDate && 'bg-primary-50 ring-2 ring-primary-500 ring-inset dark:bg-primary-950/40')}
                  >
                    <div className="flex items-center justify-between">
                      {onDayClick ? (
                        <button
                          id={id ? `${id}Day${day.iso}` : undefined}
                          type="button"
                          aria-label={`${longDate(day.iso)}${isToday ? ' (Today)' : ''}`}
                          onClick={() => { onDayClick(day.iso) }}
                          className={cn(numberStyle, isToday ? 'hover:bg-primary-700' : 'hover:bg-surface-muted')}
                        >
                          {day.day}
                        </button>
                      ) : (
                        <span className={numberStyle}>{day.day}</span>
                      )}
                    </div>
                    {loading ? (
                      day.inMonth && <Skeleton height="sm" />
                    ) : (
                      <>
                        {shown.map((event) => {
                          // The name is drawn on the first day of the event and on the first day of each week row; there it runs along the bar over the days the event still covers in this row.
                          const labelled = !event.span || event.span === 'start' || day.iso === week[0]?.iso
                          const run = event.group === undefined ? 1 : runInWeek(event.group, dayIndex)
                          const along = labelled && event.span !== undefined && run > 1
                          const chip = (
                            <button
                              id={id ? `${id}Event${String(event.id)}` : undefined}
                              type="button"
                              aria-label={`${event.title}, ${longDate(event.date)}`}
                              title={renderEventHover ? undefined : event.title}
                              onClick={() => { onEventClick?.(event) }}
                              className={cn('block min-h-6 rounded px-1.5 py-1 text-left text-xs font-medium ring-1 ring-inset transition-opacity hover:opacity-80', event.span ? SPAN[event.span] : 'w-full', along ? 'relative' : 'truncate', CALENDAR_TONE_CLASS[event.tone ?? 'primary'], !day.inMonth && 'opacity-60')}
                            >
                              {!labelled ? '\u00A0' : along ? <span className="relative z-10 block overflow-hidden text-ellipsis whitespace-nowrap" style={{ width: `calc(${String(run * 100)}% + ${String((run - 1) * 13)}px)`}}>{event.title}</span> : event.title}
                            </button>
                          )
                          return renderEventHover ? <HoverCard key={event.id} content={renderEventHover(event)}>{chip}</HoverCard> : <Fragment key={event.id}>{chip}</Fragment>
                        })}
                        {hidden > 0 && (
                          <button
                            id={id ? `${id}More${day.iso}` : undefined}
                            type="button"
                            aria-label={`${String(hidden)} More ${hidden === 1 ? 'Event' : 'Events'}, ${longDate(day.iso)}`}
                            onClick={() => { onDayClick?.(day.iso) }}
                            className="min-h-6 rounded px-1.5 py-1 text-left text-xs font-medium text-fg-muted hover:bg-surface-muted hover:text-fg"
                          >
                            +{hidden} More
                          </button>
                        )}
                      </>
                    )}
                  </div>
                )
              })}
            </div>
            )
          })}
        </div>
      </div>
    </div>
  )
}
