import { shiftIsoDate } from '@app/utilities/dateFormat'
import type { ApplicantReportFilters, InterviewReportFilters, JobReportFilters } from '../types/Report.types'

/**
 * The limits of the reports (PHASE.md JP9 D9-17, `ReportLimits` of the API); the API validator is authoritative. Page size 1 to 50, search 1 to 100, the
 * Interview Report range at most 366 days.
 */
export const REPORT_LIMITS = Object.freeze({
  search: 100,
  pageSizeMax: 50,
  jobPickerSize: 20,
  interviewRangeDays: 366,
} as const)

/** The file names the exports are saved as (the API's fixed names, D9-12). */
export const REPORT_FILE_NAMES = Object.freeze({
  job: 'JobReport.xlsx',
  applicant: 'ApplicantReport.xlsx',
  interview: 'InterviewReport.xlsx',
} as const)

/** The job states (`state` 1 to 4, the shown state of `usp_Job_Manage` 5). */
export const REPORT_JOB_STATE_OPTIONS = Object.freeze([
  { value: '1', label: 'Draft' },
  { value: '2', label: 'Scheduled' },
  { value: '3', label: 'Open' },
  { value: '4', label: 'Closed' },
] as const)

/** The application statuses (`status` 1 to 5). */
export const REPORT_APPLICATION_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Applied' },
  { value: '2', label: 'Shortlisted' },
  { value: '3', label: 'Selected' },
  { value: '4', label: 'Not Selected' },
  { value: '5', label: 'Withdrawn' },
] as const)

/** The interview statuses (`status` 1 to 4, US spelling, F-31). */
export const REPORT_INTERVIEW_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Proposed' },
  { value: '2', label: 'Accepted' },
  { value: '3', label: 'Another Time Asked' },
  { value: '4', label: 'Canceled' },
] as const)

/** The interview modes (`mode` 1 to 3). */
export const REPORT_INTERVIEW_MODE_OPTIONS = Object.freeze([
  { value: '1', label: 'In Person' },
  { value: '2', label: 'Online' },
  { value: '3', label: 'Phone' },
] as const)

/** The Not Qualified filter (`notQualified` true; none = all). */
export const REPORT_QUALIFIED_OPTIONS = Object.freeze([{ value: 'true', label: 'Not Qualified Only' }] as const)

/** The sort of the Job Report (`sortBy` "1" to "4", D9-9). */
export const JOB_REPORT_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Published Newest First' },
  { value: '2', label: 'Title A To Z' },
  { value: '3', label: 'Closing Date Soonest' },
  { value: '4', label: 'Most Applications' },
] as const)

/** The sort of the Applicant Report (`sortBy` "1" to "4"). */
export const APPLICANT_REPORT_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Applied Newest First' },
  { value: '2', label: 'Applied Oldest First' },
  { value: '3', label: 'Name A To Z' },
  { value: '4', label: 'Job Title' },
] as const)

/** The sort of the Interview Report (`sortBy` "1" to "3"). */
export const INTERVIEW_REPORT_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Start Soonest' },
  { value: '2', label: 'Start Latest' },
  { value: '3', label: 'Applicant Name' },
] as const)

/** The default sort of every report. */
export const DEFAULT_REPORT_SORT = '1'

/** The texts of the filter rules: sentence case, each names its field (the API's texts win, F-11). */
export const REPORT_MESSAGES = Object.freeze({
  postedToBeforeFrom: 'Posted To must be on or after Posted From.',
  appliedToBeforeFrom: 'Applied To must be on or after Applied From.',
  startsFromRequired: 'Starts From is required.',
  startsToRequired: 'Starts To is required.',
  startsToBeforeFrom: 'Starts To must be on or after Starts From.',
  startsRangeTooLong: `Starts To must be at most ${String(REPORT_LIMITS.interviewRangeDays)} days after Starts From.`,
} as const)

/** Body texts of the page (sentence case). */
export const REPORT_HINTS = Object.freeze({
  times: 'Times are shown in your local time; the Excel file shows them in UTC.',
  underAge: 'An applicant under 18 is never named in an Excel file.',
} as const)

/** The message of a date range whose end is before its start, else `undefined` (`yyyy-MM-dd` texts compare in date order). */
const rangeError = (from: string, to: string, message: string): string | undefined => (from !== '' && to !== '' && to < from ? message : undefined)

/** The error of the Posted To filter, or `undefined`. */
export const jobReportFilterError = (filters: JobReportFilters): string | undefined => rangeError(filters.postedFrom, filters.postedTo, REPORT_MESSAGES.postedToBeforeFrom)

/** The error of the Applied To filter, or `undefined`. */
export const applicantReportFilterError = (filters: ApplicantReportFilters): string | undefined => rangeError(filters.appliedFrom, filters.appliedTo, REPORT_MESSAGES.appliedToBeforeFrom)

/** The errors of the Interview Report dates: both required, in order, at most 366 days apart. */
export const interviewReportFilterErrors = (filters: InterviewReportFilters): { startsFrom?: string; startsTo?: string } => {
  if (filters.startsFrom === '') return { startsFrom: REPORT_MESSAGES.startsFromRequired, startsTo: filters.startsTo === '' ? REPORT_MESSAGES.startsToRequired : undefined }
  if (filters.startsTo === '') return { startsTo: REPORT_MESSAGES.startsToRequired }
  const order = rangeError(filters.startsFrom, filters.startsTo, REPORT_MESSAGES.startsToBeforeFrom)
  if (order) return { startsTo: order }
  return filters.startsTo > shiftIsoDate(filters.startsFrom, 0, REPORT_LIMITS.interviewRangeDays) ? { startsTo: REPORT_MESSAGES.startsRangeTooLong } : {}
}
