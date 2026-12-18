/** An ISO date (`2026-11-06`) or date-time (`2026-11-06T18:00:00`, with seconds, fraction, `Z` or an offset when present), as its parts. */
const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::\d{2}(?:\.\d+)?)?(?:Z|[+-]\d{2}:?\d{2})?)?$/

/** True when the year, month and day name a real calendar day (`2026-02-30` is not). */
const isRealDay = (year: number, month: number, day: number): boolean => {
  const date = new Date(Date.UTC(year, month - 1, day))
  return date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day
}

/**
 * A cell of a file export (Excel, CSV): an ISO date becomes the US `MM/dd/yyyy`, an ISO date-time with a time other than midnight becomes `MM/dd/yyyy hh:mm AM`; any other text
 * is returned as it is. The parts are only re-ordered, never read as a moment, so no time zone can move the day or the hour. A `Date` object is written with its local day.
 */
export const toExportDateText = (value: string | Date): string => {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return ''
    return `${String(value.getMonth() + 1).padStart(2, '0')}/${String(value.getDate()).padStart(2, '0')}/${String(value.getFullYear())}`
  }
  const match = ISO_DATE.exec(value.trim())
  if (!match) return value
  const [, year = '', month = '', day = '', hour, minute] = match
  if (!isRealDay(Number(year), Number(month), Number(day))) return value
  const date = `${month}/${day}/${year}`
  if (hour === undefined || minute === undefined || (hour === '00' && minute === '00')) return date
  const hours = Number(hour)
  return `${date} ${String(hours % 12 === 0 ? 12 : hours % 12).padStart(2, '0')}:${minute} ${hours >= 12 ? 'PM' : 'AM'}`
}

/** The moment a file was made, for its "Generated:" line: the US `MM/dd/yyyy hh:mm:ss AM` in the local time of the person; an invalid date gives `''`. */
export const toExportGeneratedText = (value: Date): string => {
  if (Number.isNaN(value.getTime())) return ''
  const two = (n: number): string => String(n).padStart(2, '0')
  const hours = value.getHours()
  return `${two(value.getMonth() + 1)}/${two(value.getDate())}/${String(value.getFullYear())} ${two(hours % 12 === 0 ? 12 : hours % 12)}:${two(value.getMinutes())}:${two(value.getSeconds())} ${hours >= 12 ? 'PM' : 'AM'}`
}
