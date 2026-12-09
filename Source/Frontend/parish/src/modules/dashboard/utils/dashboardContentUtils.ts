import { liturgicalSeasonOf, type LiturgicalSeason } from '@app/utilities/liturgicalCalendar'
import { isoDatePart, toUsDate } from '@app/utilities/dateFormat'
import { joinFilled, shortenText } from '@app/utilities/valueConvert'
import type { DashboardEvent, DashboardLiturgyDay, DashboardNewsItem } from '../types/Dashboard.types'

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

/**
 * The liturgical season of today from the shared rule-based calculator (the season only: Advent, Christmas Time, Ordinary Time, Lent, Easter Time). It knows no week, rank, colour of the day, holy
 * day or diocesan variation, so the dashboard shows only the season name and its restrained accent from it; the day's own title comes from the liturgy calendar.
 */
export const seasonToday = (): LiturgicalSeason => liturgicalSeasonOf(new Date())
