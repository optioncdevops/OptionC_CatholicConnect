import { addDays, addMonths, differenceInSeconds, endOfMonth, format, isValid, parseISO } from 'date-fns'

const toDate = (value: string | Date | null | undefined): Date | null => {
  if (!value) return null
  const date = typeof value === 'string' ? parseISO(value) : value
  return isValid(date) ? date : null
}

/** The US date `11/18/2026` (month, day, year: the one app-wide form, owner request 2026-12-04), or `-` when the value is empty or not a date. A date-only text (`2026-11-18`) is local midnight, so it never shifts a day. */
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
const HAS_OFFSET = /(Z|[+-]\d{2}:?\d{2})$/i

/** The US `MM/dd/yyyy h:mm a` text of a UTC audit timestamp (created, booked, submitted, completed). The API sends these without `Z`; they are read as UTC and shown in the browser's time zone; `-` when empty. */
export const formatUtcDateTime = (value: string | null | undefined): string => {
  const text = value?.trim() ?? ''
  return text === '' ? '-' : formatDateTime(HAS_OFFSET.test(text) ? text : `${text}Z`)
}

/** The US `MM/dd/yyyy hh:mm AM` text of a UTC audit timestamp (the API sends it without `Z`; it is read as UTC and shown in the browser's time zone); `-` when empty. */
export const formatUsDateTime = (value: string | null | undefined): string => {
  const text = value?.trim() ?? ''
  const date = toDate(text === '' ? null : HAS_OFFSET.test(text) ? text : `${text}Z`)
  return date ? format(date, 'MM/dd/yyyy hh:mm a') : '-'
}

/** The short US date `11/18/2026`, or `-` when the value is empty or not a date (same date-only rule as `formatDate`). */
export const formatDateMedium = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'MM/dd/yyyy') : '-'
}

/** The short US date and 12-hour time `11/18/2026 2:05 PM`, or `-` when empty (same time-zone rule as `formatDateTime`). */
export const formatDateTimeMedium = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'MM/dd/yyyy h:mm a') : '-'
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

/** The local `yyyy-MM-ddTHH:mm` of a date-time input as the UTC instant an API reads (`2026-11-23T14:30:00Z`); `undefined` when empty or not a date. */
export const localToUtcInstant = (value: string | null | undefined): string | undefined => {
  const text = value?.trim() ?? ''
  const date = parseISO(text)
  return text !== '' && isValid(date) ? date.toISOString().replace(/\.\d{3}Z$/, 'Z') : undefined
}

/** A UTC instant of an API (`...Z`) as the local `yyyy-MM-ddTHH:mm` of a date-time input; `''` when empty or not a date. */
export const utcInstantToLocal = (value: string | null | undefined): string => {
  const date = toDate(value?.trim())
  return date ? format(date, "yyyy-MM-dd'T'HH:mm") : ''
}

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

/** Matches a US `MM/dd/yyyy` date, the form a legacy API sends (SQL Server `CONVERT(..., 101)`). */
const US_DATE = /^(\d{2})\/(\d{2})\/(\d{4})$/

/**
 * A US `MM/dd/yyyy` date of a legacy API as `yyyy-MM-dd`; an ISO date or date-time gives its date part; `''` when there is none or it is not a
 * real date. The text is only re-ordered, never read as a time, so no time zone can shift it.
 */
export const fromUsDate = (value: string | null | undefined): string => {
  const text = value?.trim() ?? ''
  const match = US_DATE.exec(text)
  return isoDatePart(match ? `${match[3] ?? ''}-${match[1] ?? ''}-${match[2] ?? ''}` : text)
}

/** A `yyyy-MM-dd` date (or the date of an ISO date-time) as the US `MM/dd/yyyy` a legacy API reads; `''` when there is none or it is not a real date. */
export const toUsDate = (value: string | null | undefined): string => {
  const iso = isoDatePart(value)
  return iso === '' ? '' : `${iso.slice(5, 7)}/${iso.slice(8, 10)}/${iso.slice(0, 4)}`
}

/** Whether a text starts with an ISO date-time (`yyyy-MM-ddTHH:mm`). */
export const isIsoDateTime = (value: string | null | undefined): boolean => ISO_DATE_TIME_START.test(value?.trim() ?? '')

/** Matches a SQL Server date-time sent as text with a space between the date and the time (`yyyy-MM-dd HH:mm:ss`). */
const SPACED_DATE_TIME_START = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})/

/** A date-time sent with a space (`yyyy-MM-dd HH:mm:ss`, a legacy API) in the ISO form (`yyyy-MM-ddTHH:mm:ss`); other text is returned trimmed; `''` when empty. */
export const spacedToIsoDateTime = (value: string | null | undefined): string => (value ?? '').trim().replace(SPACED_DATE_TIME_START, '$1T$2')

/** The year of an ISO date or date-time (`2026` for `2026-11-19`); undefined when there is no real date. */
export const isoYear = (value: string | null | undefined): number | undefined => {
  const date = isoDatePart(value)
  return date === '' ? undefined : Number(date.slice(0, 4))
}

/** The start and the end of an event on one line: `Friday, April 30, 2021, 9:00 AM - 5:00 PM`, and both days when it spans more than one; `-` when the start is not a date. */
export const formatEventWindow = (startDate: string, startTime: string, endDate: string, endTime: string): string => {
  const start = toDate(`${startDate}T${startTime}`)
  if (!start) return '-'
  const end = toDate(`${endDate === '' ? startDate : endDate}T${endTime}`)
  const startText = format(start, 'EEEE, MMMM d, yyyy, h:mm a')
  if (!end) return startText
  return format(end, 'yyyy-MM-dd') === format(start, 'yyyy-MM-dd') ? `${startText} - ${format(end, 'h:mm a')}` : `${startText} - ${format(end, 'EEEE, MMMM d, yyyy, h:mm a')}`
}

/** Whole days, hours, minutes and seconds. */
export interface TimeLeft {
  days: number
  hours: number
  minutes: number
  seconds: number
}

const NO_TIME_LEFT: TimeLeft = { days: 0, hours: 0, minutes: 0, seconds: 0 }
const SECONDS_PER_MINUTE = 60
const SECONDS_PER_HOUR = 3600
const SECONDS_PER_DAY = 86_400

/** The time from `now` to the date and time (`yyyy-MM-dd`, `HH:mm`); all zero when it has passed or is not a date. */
export const timeUntil = (date: string, time: string, now: Date = new Date()): TimeLeft => {
  const target = toDate(`${date}T${time}`)
  if (!target) return NO_TIME_LEFT
  const total = differenceInSeconds(target, now)
  if (total <= 0) return NO_TIME_LEFT
  return {
    days: Math.floor(total / SECONDS_PER_DAY),
    hours: Math.floor((total % SECONDS_PER_DAY) / SECONDS_PER_HOUR),
    minutes: Math.floor((total % SECONDS_PER_HOUR) / SECONDS_PER_MINUTE),
    seconds: total % SECONDS_PER_MINUTE,
  }
}

/** The whole years from a date to today (an age, how long a family is registered), or `undefined` when the value is empty, not a date or in the future. */
export const wholeYearsSince = (value: string | Date | null | undefined, now: Date = new Date()): number | undefined => {
  const from = toDate(value)
  if (!from || !isValid(now) || from > now) return undefined
  const beforeAnniversary = now.getMonth() < from.getMonth() || (now.getMonth() === from.getMonth() && now.getDate() < from.getDate())
  return now.getFullYear() - from.getFullYear() - (beforeAnniversary ? 1 : 0)
}

/** The short date `18 Nov 2026` of a UTC audit timestamp (the API sends it without `Z`; it is read as UTC and shown in the browser's time zone); `-` when empty. */
export const formatUtcDate = (value: string | null | undefined): string => {
  const text = value?.trim() ?? ''
  return text === '' ? '-' : formatDateMedium(HAS_OFFSET.test(text) ? text : `${text}Z`)
}
