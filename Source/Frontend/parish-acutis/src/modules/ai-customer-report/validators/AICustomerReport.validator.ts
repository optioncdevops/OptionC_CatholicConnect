import { shiftIsoDate } from '@app/utilities/dateFormat'

/*
 * Filter rules of the AI Customer Report: a preview of the API validator of the report query, so a refused range reads the same before and after the call. The server stays authoritative.
 */

/** The limits of the report. */
export const AI_CUSTOMER_REPORT_LIMITS = Object.freeze({
  /** The longest date range of the report, in days. */
  maxRangeDays: 400,
} as const)

/** The texts of the rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_CUSTOMER_REPORT_MESSAGES = Object.freeze({
  dateFromRequired: 'From Date Is Required.',
  dateToRequired: 'To Date Is Required.',
  dateRangeInvalid: 'The From Date Must Not Be After The To Date.',
  dateRangeTooLong: 'The Date Range Must Be Shorter Than 400 Days.',
} as const)

/** The problem with the date range of the report, or `undefined` when it is acceptable: both dates are required, in order, and the range (first day to last day) is shorter than 400 days. */
export const validateCustomerReportRange = (dateFrom: string, dateTo: string): string | undefined => {
  if (dateFrom === '') return AI_CUSTOMER_REPORT_MESSAGES.dateFromRequired
  if (dateTo === '') return AI_CUSTOMER_REPORT_MESSAGES.dateToRequired
  if (dateFrom > dateTo) return AI_CUSTOMER_REPORT_MESSAGES.dateRangeInvalid
  return shiftIsoDate(dateFrom, 0, AI_CUSTOMER_REPORT_LIMITS.maxRangeDays - 1) < dateTo ? AI_CUSTOMER_REPORT_MESSAGES.dateRangeTooLong : undefined
}
