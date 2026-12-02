import { differenceInSeconds, format, isValid, parseISO } from 'date-fns'

const toDate = (value: string | Date | null | undefined): Date | null => {
  if (!value) return null
  const date = typeof value === 'string' ? parseISO(value) : value
  return isValid(date) ? date : null
}

/** `06 Nov 2026`, or `-` when the value is empty or not a date. */
export const formatDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'dd MMM yyyy') : '-'
}

/** `06 Nov 2026, 2:05 PM` (12-hour, the same as the admin app). */
export const formatDateTime = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'dd MMM yyyy, h:mm a') : '-'
}

/** Matches a date-time that already carries `Z` or an offset (`+05:30`). */
const HAS_OFFSET = /(Z|[+-]\d{2}:?\d{2})$/i

/** A UTC audit timestamp (created, answered) in the browser's time zone; the API sends it without `Z`; `-` when empty. */
export const formatUtcDateTime = (value: string | null | undefined): string => {
  const text = value?.trim() ?? ''
  return text === '' ? '-' : formatDateTime(HAS_OFFSET.test(text) ? text : `${text}Z`)
}

/** `yyyy-MM-dd`, the value of a native date input. */
export const toInputDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'yyyy-MM-dd') : ''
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

/** True when the date (or the date part of a date-time) is after today in the local time zone; false when it is today, earlier or empty. */
export const isFutureIsoDate = (value: string, now: Date = new Date()): boolean => {
  const date = isoDatePart(value)
  const today = todayIsoDate(now)
  return date !== '' && today !== '' && date > today
}

/** The start and the end of an event on one line: `Friday, 30 April 2021, 9:00 AM - 5:00 PM`, and both days when it spans more than one; `-` when the start is not a date. */
export const formatEventWindow = (startDate: string, startTime: string, endDate: string, endTime: string): string => {
  const start = toDate(`${startDate}T${startTime}`)
  if (!start) return '-'
  const end = toDate(`${endDate === '' ? startDate : endDate}T${endTime}`)
  const startText = format(start, 'EEEE, d MMMM yyyy, h:mm a')
  if (!end) return startText
  return format(end, 'yyyy-MM-dd') === format(start, 'yyyy-MM-dd') ? `${startText} - ${format(end, 'h:mm a')}` : `${startText} - ${format(end, 'EEEE, d MMMM yyyy, h:mm a')}`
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

/** The English name of a month number (`1` gives `January`, short `Jan`); `''` for a number that is not a whole number from 1 to 12. */
export const monthName = (month: number, style: 'long' | 'short' = 'long'): string =>
  Number.isInteger(month) && month >= 1 && month <= 12 ? format(new Date(2000, month - 1, 1), style === 'long' ? 'MMMM' : 'MMM') : ''

/** The year of an ISO date or date-time (`2026` for `2026-11-19`); undefined when there is no real date. */
export const isoYear = (value: string | null | undefined): number | undefined => {
  const date = isoDatePart(value)
  return date === '' ? undefined : Number(date.slice(0, 4))
}
