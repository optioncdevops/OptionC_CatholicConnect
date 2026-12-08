import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import { formatDate, formatUtcDateTime, isoDatePart, monthEndIsoDate, monthStartIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, shortenText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ApplicantReportFilters, ApplicantReportQuery, InterviewReportFilters, InterviewReportQuery, JobReportFilters, JobReportQuery, ReportJobOption, ReportJobQuery, ReportTab,
} from '../types/Report.types'
import {
  DEFAULT_REPORT_SORT, REPORT_APPLICATION_STATUS_OPTIONS, REPORT_INTERVIEW_MODE_OPTIONS, REPORT_INTERVIEW_STATUS_OPTIONS, REPORT_JOB_STATE_OPTIONS, REPORT_LIMITS,
} from '../validators/Report.validator'

/** The routes the report rows open (ids in `location.state`, rule F-22). */
export const REPORT_PATHS = Object.freeze({
  reports: '/reports',
  jobDetails: '/job-details',
  applicants: '/applicants',
  applicantDetails: '/applicant-details',
} as const)

/** The tabs of Reports, in order. */
export const REPORT_TABS: readonly { key: ReportTab; id: string; label: string }[] = Object.freeze([
  { key: 'job', id: 'tabJobReport', label: 'Job Report' },
  { key: 'applicant', id: 'tabApplicantReport', label: 'Applicant Report' },
  { key: 'interview', id: 'tabInterviewReport', label: 'Interview Report' },
])

/** The open tab from the route state (`{ tab }`), else the Job Report. */
export const tabFromState = (state: unknown): ReportTab => {
  const tab = (state as { tab?: unknown } | null)?.tab
  return REPORT_TABS.find((item) => item.key === tab)?.key ?? 'job'
}

/** The search text of the table, trimmed to at most 100 characters; `undefined` when empty. */
const searchOf = (state: TableState): string | undefined => emptyToUndefined(shortenText(emptyToUndefined(state.search) ?? '', REPORT_LIMITS.search))

/** The paging of a report query (page size within the API's maximum of 50). */
const pageOf = (state: TableState) => ({ search: searchOf(state), pageNumber: state.pageIndex + 1, pageSize: Math.min(state.pageSize, REPORT_LIMITS.pageSizeMax) })

/** The table state with the page size within the API's maximum (50). */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, REPORT_LIMITS.pageSizeMax) })

//#region Filters
/** The filters of a new Job Report: every job, published newest first. */
export const INITIAL_JOB_REPORT_FILTERS: JobReportFilters = Object.freeze({ state: '', postedFrom: '', postedTo: '', sortBy: DEFAULT_REPORT_SORT })

/** The filters of a new Applicant Report: every application, applied newest first. */
export const INITIAL_APPLICANT_REPORT_FILTERS: ApplicantReportFilters = Object.freeze({ jobId: '', status: '', appliedFrom: '', appliedTo: '', notQualified: '', sortBy: DEFAULT_REPORT_SORT })

/** The filters of a new Interview Report: the current month, start soonest. */
export const initialInterviewReportFilters = (): InterviewReportFilters => {
  const today = todayIsoDate()
  return { startsFrom: monthStartIsoDate(today), startsTo: monthEndIsoDate(today), jobId: '', status: '', mode: '', sortBy: DEFAULT_REPORT_SORT }
}

/** The query of the Job Report. */
export const toJobReportQuery = (filters: JobReportFilters, state: TableState): JobReportQuery => ({
  ...pageOf(state),
  state: toPositiveInt(filters.state),
  postedFrom: emptyToUndefined(filters.postedFrom),
  postedTo: emptyToUndefined(filters.postedTo),
  sortBy: filters.sortBy,
})

/** The query of the Applicant Report. */
export const toApplicantReportQuery = (filters: ApplicantReportFilters, state: TableState): ApplicantReportQuery => ({
  ...pageOf(state),
  jobId: toPositiveInt(filters.jobId),
  status: toPositiveInt(filters.status),
  appliedFrom: emptyToUndefined(filters.appliedFrom),
  appliedTo: emptyToUndefined(filters.appliedTo),
  notQualified: filters.notQualified === 'true' ? true : undefined,
  sortBy: filters.sortBy,
})

/** The query of the Interview Report. */
export const toInterviewReportQuery = (filters: InterviewReportFilters, state: TableState): InterviewReportQuery => ({
  ...pageOf(state),
  startsFrom: filters.startsFrom,
  startsTo: filters.startsTo,
  jobId: toPositiveInt(filters.jobId),
  status: toPositiveInt(filters.status),
  mode: toPositiveInt(filters.mode),
  sortBy: filters.sortBy,
})

/** The query of the job picker: the title search, newest first. */
export const toJobPickerQuery = (search: string): ReportJobQuery => ({ pageNumber: 1, pageSize: REPORT_LIMITS.jobPickerSize, search: emptyToUndefined(search), sortBy: 'CreatedAt', sortDescending: true })

/** The options of the job picker; the chosen job stays an option when the search does not list it (its title kept by the tab). */
export const jobPickerOptions = (jobs: readonly ReportJobOption[] | undefined, chosen: FieldOption | null): FieldOption[] => {
  const options = (jobs ?? []).map((job) => ({ value: idToText(job.id), label: job.title }))
  if (chosen && !options.some((option) => option.value === chosen.value)) options.unshift(chosen)
  return options
}
//#endregion

//#region Display
/** The word of an option value (`'' ` when unknown). */
const optionLabel = (options: readonly { value: string; label: string }[], value: number): string => options.find((option) => option.value === idToText(value))?.label ?? ''

/** The word of a job state. */
export const jobStateName = (state: number): string => optionLabel(REPORT_JOB_STATE_OPTIONS, state)

/** The badge tone of a job state (as My Jobs). */
export const jobStateTone = (state: number): 'neutral' | 'info' | 'success' | 'warning' => {
  if (state === 2) return 'info'
  if (state === 3) return 'success'
  return state === 4 ? 'warning' : 'neutral'
}

/** The word of an application status. */
export const applicationStatusName = (status: number): string => optionLabel(REPORT_APPLICATION_STATUS_OPTIONS, status)

/** The badge tone of an application status (as Applicants). */
export const applicationStatusTone = (status: number): 'neutral' | 'info' | 'success' | 'warning' | 'primary' => {
  if (status === 1) return 'info'
  if (status === 2) return 'primary'
  if (status === 3) return 'success'
  return status === 4 ? 'warning' : 'neutral'
}

/** The word of an interview status. */
export const interviewStatusName = (status: number): string => optionLabel(REPORT_INTERVIEW_STATUS_OPTIONS, status)

/** The badge tone of an interview status. */
export const interviewStatusTone = (status: number): 'info' | 'success' | 'warning' | 'neutral' => {
  if (status === 1) return 'info'
  if (status === 2) return 'success'
  return status === 3 ? 'warning' : 'neutral'
}

/** The word of an interview mode. */
export const interviewModeName = (mode: number): string => optionLabel(REPORT_INTERVIEW_MODE_OPTIONS, mode)

/** A UTC instant in the viewer's local time (`-` when empty). */
export const instantText = (value: string | null | undefined): string => formatUtcDateTime(value)

/** A date as display text (`-` when empty). */
export const dateText = (value: string | null | undefined): string => formatDate(isoDatePart(value))

/** Yes / No of a flag. */
export const yesNo = (value: boolean): string => (value ? 'Yes' : 'No')
//#endregion
