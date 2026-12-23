import { addDays, addMonths, endOfMonth, format, getDate, getDay, isValid, parseISO, startOfMonth } from 'date-fns'

/** The place of a weekday in its month; the fifth is the last one, because most months have no fifth. */
const ORDINALS = ['First', 'Second', 'Third', 'Fourth', 'Last'] as const

/** The place (1 to 5) of a day among the same weekdays of its month: 4 December 2026 is the first Friday. */
const placeInMonth = (date: Date): number => Math.floor((getDate(date) - 1) / 7) + 1

/** The weekday rule of a start date (`First Friday`, `Last Saturday`), or `''` without a date: the same rule as `dbo.fn_ChurchEvent_WeekdayOfMonth`. */
export const weekdayOfMonthText = (startDate: string): string => {
  const date = parseISO(startDate)
  return isValid(date) ? `${ORDINALS[placeInMonth(date) - 1] ?? ''} ${format(date, 'EEEE')}` : ''
}

/** The day of the month of a start date (`4`), or `''` without a date. */
export const dayOfMonthText = (startDate: string): string => {
  const date = parseISO(startDate)
  return isValid(date) ? format(date, 'd') : ''
}

/** The same weekday in the month after a start date as `yyyy-MM-dd` (the first Friday of the next month), or `''` without a date. */
export const nextWeekdayOfMonth = (startDate: string): string => {
  const date = parseISO(startDate)
  if (!isValid(date)) return ''
  const place = placeInMonth(date)
  const month = addMonths(startOfMonth(date), 1)
  const last = endOfMonth(month)
  const next = place === ORDINALS.length ? addDays(last, -((getDay(last) - getDay(date) + 7) % 7)) : addDays(month, ((getDay(date) - getDay(month) + 7) % 7) + 7 * (place - 1))
  return format(next, 'yyyy-MM-dd')
}
