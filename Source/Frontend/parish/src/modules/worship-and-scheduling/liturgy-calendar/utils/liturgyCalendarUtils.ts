import { parseISO } from 'date-fns'
import { addMonths, buildMonthGrid, type CalendarEvent } from '@app/components/calendar'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import type { LiturgyReading, LiturgyReadingLine } from '../types/LiturgyCalendar.types'

/** The first day of the current month. */
export const currentLiturgyMonth = (): Date => addMonths(parseISO(todayIsoDate()), 0)

/** The first and the last day (`yyyy-MM-dd`) the calendar grid of a month shows (the API reads at most 62 days; a grid spans at most 42). */
export const liturgyRange = (month: Date): { fromDate: string; toDate: string } => {
  const days = buildMonthGrid(month).flat()
  return { fromDate: days[0]?.iso ?? '', toDate: days[days.length - 1]?.iso ?? '' }
}

/** One calendar event per reading: the title on its day, a day of special in the warning tone. */
export const toLiturgyEvents = (readings: LiturgyReading[]): CalendarEvent[] =>
  readings.map((reading) => ({ id: reading.id, date: isoDatePart(reading.liturgyDate), title: reading.title, tone: reading.dayOfSpecial ? 'warning' : 'primary' }))

/** The filled lines of the reading dialog, in the legacy order. */
export const liturgyReadingLines = (reading: LiturgyReading): LiturgyReadingLine[] =>
  [
    { id: 'txtLiturgyDayOfSpecial', label: 'Day Of Special', value: reading.dayOfSpecial },
    { id: 'txtLiturgyFirstReading', label: 'First Reading', value: reading.firstReading },
    { id: 'txtLiturgyPsalms', label: 'Psalms', value: reading.psalms },
    { id: 'txtLiturgySecondReading', label: 'Second Reading', value: reading.secondReading },
    { id: 'txtLiturgyAlleluia', label: 'Alleluia', value: reading.alleluia },
    { id: 'txtLiturgyGospel', label: 'Gospel', value: reading.gospel },
    { id: 'txtLiturgyNotes', label: 'Notes', value: reading.notes },
  ]
    .filter((line): line is LiturgyReadingLine => line.value !== null && line.value.trim() !== '')