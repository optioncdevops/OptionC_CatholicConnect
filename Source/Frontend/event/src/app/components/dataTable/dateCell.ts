/**
 * The date text a table cell shows (`formatDate` `30 Jan 2027`, `formatDateTime` `30 Jan 2027, 9:30 AM`, the US `01/30/2027` with an optional time, the long
 * `Saturday, January 30, 2027` and a raw ISO date or date-time). Such a cell stays on one line and its column takes the width of the date (owner request 2026-12-04).
 */
const DATE_TEXT: readonly RegExp[] = [
  /^\d{1,2} [A-Z][a-z]{2} \d{4}(, \d{1,2}:\d{2} [AP]M)?$/,
  /^\d{2}\/\d{2}\/\d{4}( \d{1,2}:\d{2} [AP]M)?$/,
  /^[A-Z][a-z]+, [A-Z][a-z]+ \d{1,2}, \d{4}$/,
  /^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?)?$/,
]

/** Whether a cell value is date text that should not wrap. */
export const isDateCellValue = (value: unknown): boolean => typeof value === 'string' && DATE_TEXT.some((pattern) => pattern.test(value.trim()))
