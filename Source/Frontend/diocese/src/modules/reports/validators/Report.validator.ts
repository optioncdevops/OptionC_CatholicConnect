import type { DateRange } from '@app/components/formControls'

/*
 * Rules of the general report screens (Directory, Congregation Report, Pastor Transfer report): a preview of the API validators (`ReportController`, authoritative). Only the Pastor
 * Transfer report has an input of its own, the date range; the other filters are choices from a list. A parish, a type or a window that is not valid is decided by the server.
 */

/** The texts of the filter rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const REPORT_MESSAGES = Object.freeze({
  rangeRequired: 'Both From Date And To Date Are Required.',
  rangeBeforeFrom: 'To Date Cannot Be Before From Date.',
} as const)

/** The message that refuses a date range (both dates are needed, the end not before the start), or `undefined` when the range is acceptable. */
export const validateReportRange = (range: DateRange): string | undefined => {
  if (range.from === '' || range.to === '') return REPORT_MESSAGES.rangeRequired
  return range.to < range.from ? REPORT_MESSAGES.rangeBeforeFrom : undefined
}
