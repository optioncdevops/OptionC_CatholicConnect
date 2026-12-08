/**
 * Plain calendar-date helpers for `MonthCalendar`. A day is a local year / month / day, written as 'yyyy-MM-dd'.
 * Dates are always built from numbers and never parsed from a string with `new Date(...)` (that reads the text as UTC and
 * can move the day), so no time zone ever shifts a date.
 */
export type WeekStart = 0 | 1

export interface CalendarDay {
  /** 'yyyy-MM-dd'. */
  iso: string
  /** Day of the month, 1 to 31. */
  day: number
  /** False for a day of the previous or next month shown to fill the first or last week. */
  inMonth: boolean
}

/** The only date shape an event carries. */
export interface DatedItem {
  date: string
}

export const MONTH_NAMES = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']
export const WEEKDAY_NAMES = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']

const pad = (value: number, length: number) => String(value).padStart(length, '0')

/** 'yyyy-MM-dd' of the local year, month and day of `date`. */
export function formatIsoDate(date: Date): string {
  return `${pad(date.getFullYear(), 4)}-${pad(date.getMonth() + 1, 2)}-${pad(date.getDate(), 2)}`
}

/** Local year, month (1 to 12) and day of an 'yyyy-MM-dd' text, or null when it is not a real calendar day. */
export function parseIsoDate(iso: string): { year: number; month: number; day: number } | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso)
  if (!match) return null
  const year = Number(match[1])
  const month = Number(match[2])
  const day = Number(match[3])
  return month >= 1 && month <= 12 && day >= 1 && day <= daysInMonth(year, month) ? { year, month, day } : null
}

export function isLeapYear(year: number): boolean {
  return (year % 4 === 0 && year % 100 !== 0) || year % 400 === 0
}

/** Number of days of a month (1 to 12). */
export function daysInMonth(year: number, month: number): number {
  if (month === 2) return isLeapYear(year) ? 29 : 28
  return [4, 6, 9, 11].includes(month) ? 30 : 31
}

/** The first day of the month that is `count` months from the month of `date` (negative goes back). */
export function addMonths(date: Date, count: number): Date {
  const first = new Date(date.getFullYear(), date.getMonth(), 1)
  first.setMonth(first.getMonth() + count)
  return first
}

/** The first day of the month of `now` (the month a calendar page opens on); `now` is for tests. */
export function currentMonth(now: Date = new Date()): Date {
  return new Date(now.getFullYear(), now.getMonth(), 1)
}

/** "November 2026". */
export function monthTitle(date: Date): string {
  return `${MONTH_NAMES[date.getMonth()] ?? ''} ${String(date.getFullYear())}`
}

/** "Thursday, November 5, 2026" for 'yyyy-MM-dd' (the text itself when it is not a real day). Used in accessible names. */
export function longDate(iso: string): string {
  const parts = parseIsoDate(iso)
  if (!parts) return iso
  const weekday = WEEKDAY_NAMES[new Date(parts.year, parts.month - 1, parts.day).getDay()] ?? ''
  return `${weekday}, ${MONTH_NAMES[parts.month - 1] ?? ''} ${String(parts.day)}, ${String(parts.year)}`
}

/** Weekday names in column order for the chosen first day of the week. */
export function weekdayNames(weekStartsOn: WeekStart): string[] {
  return [...WEEKDAY_NAMES.slice(weekStartsOn), ...WEEKDAY_NAMES.slice(0, weekStartsOn)]
}

/**
 * The weeks of the month of `month`, each with seven days: from the first week that holds the 1st to the last week that holds
 * the last day, so a month spans 4 to 6 rows. Days of the neighbouring months fill the first and last row.
 */
export function buildMonthGrid(month: Date, weekStartsOn: WeekStart = 0): CalendarDay[][] {
  const year = month.getFullYear()
  const monthIndex = month.getMonth()
  const lead = (new Date(year, monthIndex, 1).getDay() - weekStartsOn + 7) % 7
  const total = daysInMonth(year, monthIndex + 1)
  const rows = Math.ceil((lead + total) / 7)
  return Array.from({ length: rows }, (_, row) =>
    Array.from({ length: 7 }, (_, column) => {
      const date = new Date(year, monthIndex, 1 - lead + row * 7 + column)
      return { iso: formatIsoDate(date), day: date.getDate(), inMonth: date.getMonth() === monthIndex }
    }),
  )
}

/** Groups items by their date. Items whose date is not a day of `grid` (another month or a bad text) are left out; the input order is kept per day. */
export function groupByDate<T extends DatedItem>(items: T[], grid: CalendarDay[][]): Map<string, T[]> {
  const groups = new Map<string, T[]>(grid.flat().map((day) => [day.iso, []]))
  for (const item of items) groups.get(item.date)?.push(item)
  return groups
}
