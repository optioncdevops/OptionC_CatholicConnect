import { liturgicalSeasonOf, type LiturgicalSeason } from '@app/utilities/liturgicalCalendar'
import { isoDatePart, toUsDate } from '@app/utilities/dateFormat'
import { joinFilled, shortenText } from '@app/utilities/valueConvert'
import type { DashboardCalendarEntry, DashboardEvent, DashboardLiturgyDay, DashboardNewsItem } from '../types/Dashboard.types'

/** A `yyyy-MM-dd` date as the US `MM/DD/YYYY` the dashboard shows; `-` when empty. A dashboard-only wrapper over the shared `toUsDate` (the shared `formatDate` keeps its `d MMM yyyy` for every other page). */
export const usDate = (value: string | null | undefined): string => {
  const text = toUsDate(value)
  return text === '' ? '-' : text
}

/** The `MM/DD` of a date, for the small date mark of a list row; `-` when empty. */
export const usMonthDay = (value: string | null | undefined): string => usDate(value).slice(0, 5)

const TIME = /^([01]\d|2[0-3]):([0-5]\d)/

/** An `HH:mm` (or `HH:mm:ss`) time as the 12-hour `h:mm AM` the US shows (`18:00` gives `6:00 PM`); `''` when there is none. */
export const usTime = (value: string | null | undefined): string => {
  const match = TIME.exec(value?.trim() ?? '')
  if (!match) return ''
  const hour = Number.parseInt(match[1] ?? '', 10)
  return `${String(hour % 12 === 0 ? 12 : hour % 12)}:${match[2] ?? '00'} ${hour < 12 ? 'AM' : 'PM'}`
}

/** The line under an event: the time (or `All Day`), the venue and the category, joined with a middle dot; whatever the event does not have is left out. */
export const eventDetails = (event: DashboardEvent): string =>
  joinFilled([event.isAllDay ? 'All Day' : usTime(event.timeFrom), event.venueName, event.categoryName], ' · ')

/**
 * The news that is on the air now: published at or before this moment and not yet expired. The news grid also answers an expired item to a role that manages news, so the dashboard checks the two
 * UTC instants of each row itself (ISO texts of the same shape compare as text), then keeps the first `limit`.
 */
export const currentNews = (items: readonly DashboardNewsItem[], limit: number): DashboardNewsItem[] => {
  const now = new Date().toISOString() // the one clock read: a moment compared with two UTC instants, not a conversion of a stored value
  return items.filter((item) => item.publishAt.slice(0, 19) <= now.slice(0, 19) && (item.expiresAt === null || item.expiresAt.slice(0, 19) > now.slice(0, 19))).slice(0, limit)
}

/** The liturgy calendar day of the given `yyyy-MM-dd`, or `undefined` when the calendar has none for it. */
export const liturgyOfToday = (days: readonly DashboardLiturgyDay[], today: string): DashboardLiturgyDay | undefined =>
  days.find((day) => isoDatePart(day.liturgyDate) === today)

/** The next days after today that carry a special day, in date order, at most `limit`. A day without one is not a celebration of the calendar. */
export const upcomingCelebrations = (days: readonly DashboardLiturgyDay[], today: string, limit: number): DashboardLiturgyDay[] =>
  days
    .filter((day) => isoDatePart(day.liturgyDate) > today && (day.dayOfSpecial ?? '').trim() !== '')
    .sort((a, b) => isoDatePart(a.liturgyDate).localeCompare(isoDatePart(b.liturgyDate)))
    .slice(0, limit)

/** One line of the Mass readings list: its stable id, label and text. */
export interface DashboardReadingLine {
  id: string
  label: string
  value: string
}

/** The readings of a day in Mass order, the Gospel excluded (it has its own part); a reading the day does not have is left out, never shown as a blank. */
export const readingLines = (day: DashboardLiturgyDay): DashboardReadingLine[] =>
  [
    { id: 'FirstReading', label: 'First Reading', value: day.firstReading },
    { id: 'Psalm', label: 'Responsorial Psalm', value: day.psalms },
    { id: 'SecondReading', label: 'Second Reading', value: day.secondReading },
    { id: 'Alleluia', label: 'Gospel Acclamation', value: day.alleluia },
  ].flatMap((line) => ((line.value ?? '').trim() === '' ? [] : [{ id: line.id, label: line.label, value: shortenText(line.value, 80) }]))

/** The Gospel field of a day, trimmed, or `''` when the day has none. */
export const gospelText = (day: DashboardLiturgyDay | undefined): string => (day?.gospel ?? '').trim()

/** Every filled line of a day for the Read Full Gospel dialog: the special day, the four readings, the Gospel and the notes, in full. */
export const fullReadingLines = (day: DashboardLiturgyDay): DashboardReadingLine[] =>
  [
    { id: 'DayOfSpecial', label: 'Special Day', value: day.dayOfSpecial },
    { id: 'FirstReading', label: 'First Reading', value: day.firstReading },
    { id: 'Psalm', label: 'Responsorial Psalm', value: day.psalms },
    { id: 'SecondReading', label: 'Second Reading', value: day.secondReading },
    { id: 'Alleluia', label: 'Gospel Acclamation', value: day.alleluia },
    { id: 'Gospel', label: 'Gospel', value: day.gospel },
    { id: 'Notes', label: 'Notes', value: day.notes },
  ].flatMap((line) => ((line.value ?? '').trim() === '' ? [] : [{ id: line.id, label: line.label, value: (line.value ?? '').trim() }]))

/** A `yyyy-MM-dd` date as that calendar day at local midnight (never shifted by a time zone), for the rule-based liturgical calendar. */
export const calendarDay = (value: string): Date => {
  const [year, month, day] = isoDatePart(value).split('-').map(Number)
  return new Date(year ?? 0, (month ?? 1) - 1, day ?? 1)
}

/**
 * The liturgical season of the given day (the parish's today) from the shared rule-based calculator (the season only: Advent, Christmas Time, Ordinary Time, Lent, Easter Time). It knows no week, rank, colour of the day, holy
 * day or diocesan variation, so the dashboard shows only the season name and its restrained accent from it; the day's own title comes from the liturgy calendar.
 */
export const seasonOf = (today: string): LiturgicalSeason => liturgicalSeasonOf(calendarDay(today))

/** The calendar category of the Liturgical Celebrations (Parish.CalendarCategory 3) and of the Parish Events (1). */
const CALENDAR_CATEGORY = Object.freeze({ parishEvents: 1, liturgical: 3 } as const)

/** The calendar sources of an event a parish plans itself: 1 a calendar item and 2 an activity (a mass, a rehearsal, a meeting or a reading is not an event). */
const EVENT_SOURCES: readonly number[] = [1, 2]

/** The feast days of the parish calendar after today in date order, shaped like a liturgy day so the celebrations block shows either source the same way (the special day is the reading's notes). */
export const calendarCelebrations = (entries: readonly DashboardCalendarEntry[], today: string, limit: number): DashboardLiturgyDay[] =>
  entries
    .filter((entry) => entry.categoryId === CALENDAR_CATEGORY.liturgical && isoDatePart(entry.startDate) > today)
    .sort((a, b) => isoDatePart(a.startDate).localeCompare(isoDatePart(b.startDate)))
    .slice(0, limit)
    .map((entry) => ({ id: entry.sourceKind * 1_000_000 + entry.sourceId, liturgyDate: entry.startDate, title: entry.title, firstReading: null, psalms: null, secondReading: null, alleluia: null, gospel: null, dayOfSpecial: (entry.notes ?? '').trim() || entry.title, notes: null }))

/** The upcoming events of the parish calendar (today and after) the parish planned itself, in date order, at most `limit`. */
export const calendarEvents = (entries: readonly DashboardCalendarEntry[], today: string, limit: number): DashboardCalendarEntry[] =>
  entries
    .filter((entry) => EVENT_SOURCES.includes(entry.sourceKind) && entry.categoryId !== CALENDAR_CATEGORY.liturgical && isoDatePart(entry.startDate) >= today)
    .slice(0, limit)

/** The line under a calendar event: the weekday, the time and the place, joined with a middle dot; whatever the entry does not have is left out. */
export const calendarEventDetails = (entry: DashboardCalendarEntry): string =>
  joinFilled([weekdayOf(entry.startDate), usTime(entry.startTime), entry.location], ' · ')

/** The English weekday name of a `yyyy-MM-dd` date (read as that calendar day, never shifted by a time zone); `''` when there is none. */
export const weekdayOf = (value: string | null | undefined): string => {
  const part = isoDatePart(value)
  if (part === '') return ''
  const [year, month, day] = part.split('-').map(Number)
  return new Intl.DateTimeFormat('en-US', { weekday: 'long' }).format(new Date(year ?? 0, (month ?? 1) - 1, day ?? 1))
}

/** The fixed-date holy days of obligation of the United States (month-day): Mary, Mother of God, the Assumption, All Saints, the Immaculate Conception and Christmas. The calendar carries no such flag, so the dashboard marks these dates itself. */
const HOLY_DAYS_OF_OBLIGATION: readonly string[] = ['01-01', '08-15', '11-01', '12-08', '12-25']

/** Whether the date is a fixed holy day of obligation (the movable Ascension is not marked: its day differs between provinces). */
export const isHolyDayOfObligation = (value: string | null | undefined): boolean => HOLY_DAYS_OF_OBLIGATION.includes(isoDatePart(value).slice(5))

/** The calendar source of a mass of the mass schedule (`ParishCalendarSource` 6). */
const MASS_SOURCE = 6

/** The next Mass of the parish calendar: the first mass of `today` that has not started at `now` (`HH:mm`, both in the parish's time zone) or on a later day (the calendar answers in date and time order). `undefined` when none is ahead. */
export const nextMass = (entries: readonly DashboardCalendarEntry[], today: string, now: string): DashboardCalendarEntry | undefined =>
  entries.find((entry) => {
    if (entry.sourceKind !== MASS_SOURCE) return false
    const day = isoDatePart(entry.startDate)
    return day > today || (day === today && (entry.startTime ?? '').slice(0, 5) >= now)
  })

/** When a mass or a request falls: `Today, 7:00 PM` for today, otherwise the weekday, the date and the time (`Sunday, 12/20 · 10:30 AM`); the time is left out when there is none. */
export const whenText = (date: string, time: string | null | undefined, today: string): string => {
  const clock = usTime(time)
  const day = isoDatePart(date) === today ? 'Today' : joinFilled([weekdayOf(date), usMonthDay(date)], ', ')
  return clock === '' ? day : isoDatePart(date) === today ? `${day}, ${clock}` : `${day} · ${clock}`
}

/** The month (three capital letters) and the day number of a `yyyy-MM-dd` date for a calendar-style date tile (`DEC`, `15`); blank parts when there is no date. */
export const dateTileParts = (value: string | null | undefined): { month: string; day: string } => {
  const part = isoDatePart(value)
  if (part === '') return { month: '', day: '' }
  const [year, month, day] = part.split('-').map(Number)
  return { month: new Intl.DateTimeFormat('en-US', { month: 'short' }).format(new Date(year ?? 0, (month ?? 1) - 1, day ?? 1)).toUpperCase(), day: String(day ?? '') }
}
