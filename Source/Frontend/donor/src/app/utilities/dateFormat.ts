import { addDays, addMonths, endOfMonth, format, isValid, parseISO } from 'date-fns'

const toDate = (value: string | Date | null | undefined): Date | null => {
  if (!value) return null
  const date = typeof value === 'string' ? parseISO(value) : value
  return isValid(date) ? date : null
}

/** The US date `11/18/2026`, or `-` when the value is empty or not a date. A date-only text (`2026-11-18`) is local midnight, so it never shifts a day. */
export const formatDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'MM/dd/yyyy') : '-'
}

/** `Wednesday, November 18, 2026` (the long US form, for a page header). */
export const formatLongDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'EEEE, MMMM d, yyyy') : '-'
}

/** The US date and 12-hour time `11/18/2026 2:05 PM`, or `-` when empty. An instant with `Z` or an offset is shown in the browser's time zone (no diocese time zone is configured). */
export const formatDateTime = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'MM/dd/yyyy h:mm a') : '-'
}

/** Matches a date-time that already carries `Z` or an offset (`+05:30`). */
const HAS_OFFSET = /(Z|[+-]d{2}:?d{2})$/i

/** The `MM/dd/yyyy h:mm a` text of a UTC audit timestamp (created, booked, submitted, completed). The API sends these without `Z`; they are read as UTC and shown in the browser's time zone; `-` when empty. */
export const formatUtcDateTime = (value: string | null | undefined): string => {
  const text = value?.trim() ?? ''
  return text === '' ? '-' : formatDateTime(HAS_OFFSET.test(text) ? text : `${text}Z`)
}

/** The short date `18 Nov 2026`, or `-` when the value is empty or not a date (same date-only rule as `formatDate`). */
export const formatDateMedium = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'd MMM yyyy') : '-'
}

/** The short date and 12-hour time `18 Nov 2026, 2:05 PM`, or `-` when empty (same time-zone rule as `formatDateTime`). */
export const formatDateTimeMedium = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'd MMM yyyy, h:mm a') : '-'
}

/** The current moment as `11/18/2026 2:05 PM` (a print footer: when the sheet was printed). */
export const formatNowDateTime = (): string => formatDateTime(new Date())

/** `yyyy-MM-dd`, the value of a native date input. */
export const toInputDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'yyyy-MM-dd') : ''
}

/** Matches the `yyyy-MM-ddTHH:mm` start of an API date-time (`2026-11-13T09:30:00`). */
const ISO_DATE_TIME_START = /^(\d{4}-\d{2}-\d{2}T\d{2}:\d{2})/

/** `yyyy-MM-ddTHH:mm`, the value of a native date-time input, taken from the text of an API date-time (never shifted by a time zone); `''` when there is none. */
export const toInputDateTime = (value: string | null | undefined): string => ISO_DATE_TIME_START.exec(value?.trim() ?? '')?.[1] ?? ''

/** Matches the `HH:mm` start of an API time (`07:30:00`) or of a time input (`07:30`). */
const TIME_START = /^([01]\d|2[0-3]):([0-5]\d)/

/** `HH:mm`, the value of a native time input (and the display of a time), from an API time (`07:30:00`); `''` when there is none. */
export const toInputTime = (value: string | null | undefined): string => {
  const match = TIME_START.exec(value?.trim() ?? '')
  return match ? `${match[1]}:${match[2]}` : ''
}

/** `HH:mm:00`, the time the API reads, from a time input (`07:30`); `''` when there is none. */
export const toApiTime = (value: string | null | undefined): string => {
  const time = toInputTime(value)
  return time === '' ? '' : `${time}:00`
}

/** Matches the `yyyy-MM-dd` start of an API date (`2026-11-10`) or date-time (`2026-11-10T09:30:00Z`). */
const ISO_DATE_START = /^(\d{4}-\d{2}-\d{2})/

/** Today's date in the local time zone as `yyyy-MM-dd` (`now` is for tests); `''` when `now` is not a valid date. */
export const todayIsoDate = (now: Date = new Date()): string => (isValid(now) ? format(now, 'yyyy-MM-dd') : '')

/** The `yyyy-MM-dd` part of an API date or date-time, taken from the text (never shifted by a time zone); `''` when there is none or it is not a real date. */
export const isoDatePart = (value: string | null | undefined): string => {
  const part = ISO_DATE_START.exec(value?.trim() ?? '')?.[1] ?? ''
  return part !== '' && isValid(parseISO(part)) ? part : ''
}

/**
 * The `yyyy-MM-dd` date some months and days after (negative: before) an ISO date, months first; a day past the end of a shorter month is clamped
 * (`2026-01-31` + 1 month = `2026-02-28`); `''` when the date is empty or not a real date.
 */
export const shiftIsoDate = (value: string | null | undefined, months: number, days = 0): string => {
  const part = isoDatePart(value)
  return part === '' ? '' : format(addDays(addMonths(parseISO(part), months), days), 'yyyy-MM-dd')
}

/** The first day of the month of an ISO date (`2026-11-15` gives `2026-11-01`); `''` when the date is empty or not a real date. */
export const monthStartIsoDate = (value: string | null | undefined): string => {
  const part = isoDatePart(value)
  return part === '' ? '' : `${part.slice(0, 8)}01`
}

/** The last day of the month of an ISO date (`2026-02-10` gives `2026-02-28`); `''` when the date is empty or not a real date. */
export const monthEndIsoDate = (value: string | null | undefined): string => {
  const part = isoDatePart(value)
  return part === '' ? '' : format(endOfMonth(parseISO(part)), 'yyyy-MM-dd')
}

/** The English name of a month number (`1` gives `January`, short `Jan`); `''` for a number that is not a whole number from 1 to 12. */
export const monthName = (month: number, style: 'long' | 'short' = 'long'): string =>
  Number.isInteger(month) && month >= 1 && month <= 12 ? format(new Date(2000, month - 1, 1), style === 'long' ? 'MMMM' : 'MMM') : ''

/** True when the date (or the date part of a date-time) is after today in the local time zone; false when it is today, earlier or empty. */
export const isFutureIsoDate = (value: string, now: Date = new Date()): boolean => {
  const date = isoDatePart(value)
  const today = todayIsoDate(now)
  return date !== '' && today !== '' && date > today
}

/** Matches the `HH:mm` of an API date-time (`2026-11-10T09:30:00`). */
const ISO_TIME_PART = /T(\d{2}:\d{2})/

/** Matches the `HH:mm` value of a native time input. */
const INPUT_TIME = /^\d{2}:\d{2}$/

/** The `HH:mm` part of an API date-time, taken from the text (never shifted by a time zone); `''` when there is none. */
export const isoTimePart = (value: string | null | undefined): string => ISO_TIME_PART.exec(value?.trim() ?? '')?.[1] ?? ''

/** A date (`yyyy-MM-dd`) and a time (`HH:mm`) of two native inputs as the API date-time `yyyy-MM-ddTHH:mm:00`; `''` when either is empty or not in that form. */
export const joinDateTime = (date: string, time: string): string => (isoDatePart(date) !== '' && INPUT_TIME.test(time) ? `${date}T${time}:00` : '')

/** The calendar year of a date in the local time zone (`2026`), today's by default; `0` for an invalid date. */
export const currentYear = (now: Date = new Date()): number => (isValid(now) ? now.getFullYear() : 0)
