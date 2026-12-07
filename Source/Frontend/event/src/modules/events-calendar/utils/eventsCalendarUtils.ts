import { addDays, format, parseISO } from 'date-fns'
import { buildMonthGrid, formatIsoDate, type CalendarEvent, type CalendarTone } from '@app/components/calendar'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import type { CalendarEntry } from '../types/EventsCalendar.types'

/** The first and the last day (`yyyy-MM-dd`) the calendar grid of a month shows (the API reads at most 62 days; a grid spans at most 42). */
export const calendarRange = (month: Date): { startDate: string; endDate: string } => {
  const days = buildMonthGrid(month).flat()
  return { startDate: days[0]?.iso ?? '', endDate: days[days.length - 1]?.iso ?? '' }
}

/** The tone of an event by its days: past in neutral, running today in success, coming in primary. */
export const calendarTone = (startDay: string, endDay: string, today: string): CalendarTone => {
  if (endDay < today) return 'neutral'
  return startDay <= today ? 'success' : 'primary'
}

/** One calendar event per day of each event (a multi-day event shows on every day of the window it covers, its days joined into one bar by `span` and tied by `group`, so the name runs along the bar on the first day of each week); the days are the ones of the event's own time zone. */
export const toCalendarEvents = (entries: CalendarEntry[], windowStart: string, windowEnd: string): CalendarEvent[] => {
  const today = todayIsoDate()
  return entries.flatMap((entry) => {
    const startDay = isoDatePart(entry.startsAt)
    const endDay = isoDatePart(entry.endsAt)
    const tone = calendarTone(startDay, endDay, today)
    const days: CalendarEvent[] = []
    for (let day = parseISO(startDay); formatIsoDate(day) <= endDay && days.length < 62; day = addDays(day, 1)) {
      const iso = format(day, 'yyyy-MM-dd')
      const span = startDay === endDay ? undefined : iso === startDay ? 'start' : iso === endDay ? 'end' : 'middle'
      if (iso >= windowStart && iso <= windowEnd) days.push({ id: `${String(entry.id)}-${iso}`, date: iso, title: entry.name, tone, group: entry.id, ...(span ? { span } : {}) })
    }
    return days
  })
}

/** The event id of a calendar event built by `toCalendarEvents` (its id is `{eventId}-{yyyy-MM-dd}`). */
export const calendarEventId = (event: CalendarEvent): string => String(event.id).split('-')[0] ?? ''

/** The text of the mode of an event (0 Offline, 1 Online). */
export const calendarModeText = (mode: number): string => (mode === 1 ? 'Online' : 'Offline')
