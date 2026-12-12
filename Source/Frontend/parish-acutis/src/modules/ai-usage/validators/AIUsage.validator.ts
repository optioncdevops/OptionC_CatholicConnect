import { shiftIsoDate } from '@app/utilities/dateFormat'

/*
 * Filter rules of the AI Usage screens: a preview of the API validators (`AIUsageRangeDTOValidator`, `AIUsageSummaryQueryDTOValidator`) that shows the same rules, so a refused range reads the
 * same before and after the call. The server stays authoritative.
 */

/** The limits of the usage lists. */
export const AI_USAGE_LIMITS = Object.freeze({
  /** The longest date range of the usage lists, in days (`AIUsageLimits.MaxRangeDays`). */
  maxRangeDays: 400,
} as const)

/** The texts of the rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_USAGE_MESSAGES = Object.freeze({
  dateFromRequired: 'From Date Is Required.',
  dateToRequired: 'To Date Is Required.',
  dateRangeInvalid: 'The From Date Must Not Be After The To Date.',
  dateRangeTooLong: 'The Date Range Must Be Shorter Than 400 Days.',
} as const)

/**
 * The problem with a date range of a usage list, or `undefined` when it is acceptable. `required` is true for the summary (both dates) and false for the detail (a date may be left empty);
 * the range counts from the first day to the last and must be shorter than `AI_USAGE_LIMITS.maxRangeDays` days (the same rule as the API).
 */
export const validateUsageRange = (dateFrom: string, dateTo: string, required: boolean): string | undefined => {
  if (required && dateFrom === '') return AI_USAGE_MESSAGES.dateFromRequired
  if (required && dateTo === '') return AI_USAGE_MESSAGES.dateToRequired
  if (dateFrom === '' || dateTo === '') return undefined
  if (dateFrom > dateTo) return AI_USAGE_MESSAGES.dateRangeInvalid
  return shiftIsoDate(dateFrom, 0, AI_USAGE_LIMITS.maxRangeDays - 1) < dateTo ? AI_USAGE_MESSAGES.dateRangeTooLong : undefined
}
