import { format, isValid, parseISO } from 'date-fns'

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

/** `06 Nov 2026, 14:05`. */
export const formatDateTime = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'dd MMM yyyy, HH:mm') : '-'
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

/** Matches the `HH:mm` of an API date-time (`2026-11-10T09:30:00`). */
const ISO_TIME_PART = /T(\d{2}:\d{2})/

/** Matches the `HH:mm` value of a native time input. */
const INPUT_TIME = /^\d{2}:\d{2}$/

/** The `HH:mm` part of an API date-time, taken from the text (never shifted by a time zone); `''` when there is none. */
export const isoTimePart = (value: string | null | undefined): string => ISO_TIME_PART.exec(value?.trim() ?? '')?.[1] ?? ''

/** A date (`yyyy-MM-dd`) and a time (`HH:mm`) of two native inputs as the API date-time `yyyy-MM-ddTHH:mm:00`; `''` when either is empty or not in that form. */
export const joinDateTime = (date: string, time: string): string => (isoDatePart(date) !== '' && INPUT_TIME.test(time) ? `${date}T${time}:00` : '')
