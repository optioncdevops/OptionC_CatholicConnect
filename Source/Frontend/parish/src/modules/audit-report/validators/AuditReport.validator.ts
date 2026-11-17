import { z } from 'zod'
import { toPositiveInt } from '@app/utilities/valueConvert'

/** The rules of `AuditReportQueryDTOValidator` (`AuditReportLimits`, script 104); the API is authoritative. */
export const AUDIT_REPORT_LIMITS = Object.freeze({ minYear: 1800, maxYear: 2200, maxYears: 50, yearDigits: 4 } as const)

/** The categories of the report as the texts of the select (the API's `AuditReportCategory`). */
export const AUDIT_REPORT_CATEGORY = Object.freeze({ all: '0', families: '1', baptisms: '2', confirmations: '3', matrimonies: '4' } as const)

/** The texts of the filter rules (the same as the API validator, `ParishMessages`). */
export const AUDIT_REPORT_MESSAGES = Object.freeze({
  fromYearRequired: 'From Year Is Required.',
  toYearRequired: 'To Year Is Required.',
  fromYearInvalid: 'From Year Must Be Between 1800 And 2200.',
  toYearInvalid: 'To Year Must Be Between 1800 And 2200.',
  toYearBeforeFromYear: 'To Year Cannot Be Before From Year.',
  tooManyYears: 'The Report Can Cover At Most 50 Years.',
  categoryRequired: 'Category Is Required.',
} as const)

const YEAR = /^\d{4}$/

/** A year text within the allowed years. */
const isYear = (value: string): boolean => YEAR.test(value) && value >= String(AUDIT_REPORT_LIMITS.minYear) && value <= String(AUDIT_REPORT_LIMITS.maxYear)

/** The schema of the filters: both years within the allowed years, the last not before the first, at most 50 years, a category. */
export const auditReportSchema = z
  .object({
    fromYear: z.string().trim().min(1, AUDIT_REPORT_MESSAGES.fromYearRequired).refine(isYear, AUDIT_REPORT_MESSAGES.fromYearInvalid),
    toYear: z.string().trim().min(1, AUDIT_REPORT_MESSAGES.toYearRequired).refine(isYear, AUDIT_REPORT_MESSAGES.toYearInvalid),
    category: z.string().min(1, AUDIT_REPORT_MESSAGES.categoryRequired),
  })
  .superRefine((v, ctx) => {
    if (!isYear(v.fromYear) || !isYear(v.toYear)) return
    const from = toPositiveInt(v.fromYear) ?? 0
    const to = toPositiveInt(v.toYear) ?? 0
    if (to < from) ctx.addIssue({ code: 'custom', path: ['toYear'], message: AUDIT_REPORT_MESSAGES.toYearBeforeFromYear })
    else if (to - from >= AUDIT_REPORT_LIMITS.maxYears) ctx.addIssue({ code: 'custom', path: ['toYear'], message: AUDIT_REPORT_MESSAGES.tooManyYears })
  })
