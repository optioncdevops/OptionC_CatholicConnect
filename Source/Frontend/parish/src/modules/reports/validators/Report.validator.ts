import { z } from 'zod'

/** The texts of the filter rules (the same as the API validators, `ParishMessages`); the API is authoritative. */
export const REPORT_MESSAGES = Object.freeze({
  fromDateRequired: 'Date From Is Required.',
  toDateRequired: 'Date To Is Required.',
  toBeforeFrom: 'Date To Cannot Be Before Date From.',
  birthToBeforeFrom: 'Date Of Birth To Cannot Be Before Date Of Birth From.',
  genderInvalid: 'The Selected Gender Is Not Valid.',
  maritalStatusInvalid: 'The Selected Marital Status Is Not Valid.',
  statusInvalid: 'The Selected Status Is Not Valid.',
} as const)

/** The display limits of the report grids: the characters of a note shown in the Member Notes grid (the print and the export hold the whole note). */
export const REPORT_LIMITS = Object.freeze({ notePreviewLength: 120 } as const)

/** The values the parish member filters accept (`ReportLimits`: gender 0 or 1, marital status 1 or 2); the select texts of "all" are empty. */
export const REPORT_CHOICES = Object.freeze({ male: '0', female: '1', single: '1', married: '2' } as const)

/** The schema of a range report: both days required, the last not before the first (`yyyy-MM-dd` texts compare in date order). */
export const reportRangeSchema = z
  .object({
    fromDate: z.string().min(1, REPORT_MESSAGES.fromDateRequired),
    toDate: z.string().min(1, REPORT_MESSAGES.toDateRequired),
  })
  .superRefine((v, ctx) => {
    if (v.fromDate !== '' && v.toDate !== '' && v.toDate < v.fromDate) ctx.addIssue({ code: 'custom', path: ['toDate'], message: REPORT_MESSAGES.toBeforeFrom })
  })

/** The schema of the Mass Request Report: both request days required and in order (as the range reports), the status empty (all) or 1 to 3. */
export const massRequestReportSchema = z
  .object({
    fromDate: z.string().min(1, REPORT_MESSAGES.fromDateRequired),
    toDate: z.string().min(1, REPORT_MESSAGES.toDateRequired),
    status: z.string().refine((value) => value === '' || value === '1' || value === '2' || value === '3', REPORT_MESSAGES.statusInvalid),
  })
  .superRefine((v, ctx) => {
    if (v.fromDate !== '' && v.toDate !== '' && v.toDate < v.fromDate) ctx.addIssue({ code: 'custom', path: ['toDate'], message: REPORT_MESSAGES.toBeforeFrom })
  })

/** The schema of the parish member report: every filter optional; the last day of each range not before its first. */
export const parishMemberReportSchema = z
  .object({
    fromDate: z.string(),
    toDate: z.string(),
    birthFromDate: z.string(),
    birthToDate: z.string(),
    gender: z.string().refine((value) => value === '' || value === REPORT_CHOICES.male || value === REPORT_CHOICES.female, REPORT_MESSAGES.genderInvalid),
    maritalStatus: z.string().refine((value) => value === '' || value === REPORT_CHOICES.single || value === REPORT_CHOICES.married, REPORT_MESSAGES.maritalStatusInvalid),
  })
  .superRefine((v, ctx) => {
    if (v.fromDate !== '' && v.toDate !== '' && v.toDate < v.fromDate) ctx.addIssue({ code: 'custom', path: ['toDate'], message: REPORT_MESSAGES.toBeforeFrom })
    if (v.birthFromDate !== '' && v.birthToDate !== '' && v.birthToDate < v.birthFromDate) ctx.addIssue({ code: 'custom', path: ['birthToDate'], message: REPORT_MESSAGES.birthToBeforeFrom })
  })
