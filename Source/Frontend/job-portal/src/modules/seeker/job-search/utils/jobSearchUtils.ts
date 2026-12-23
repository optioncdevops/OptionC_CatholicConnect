import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, idToText, queryParam, shortenText, toPositiveInt } from '@app/utilities/valueConvert'
import type { EmployerJobsQuery, EmployerKey, JobCard, JobForYouCard, JobLookup, JobPageDetail, JobPageFact, JobPageQuery, JobReasonChip, JobSearchFilters, JobSearchQuery } from '../types/JobSearch.types'
import {
  APPLICATION_STATUS_OPTIONS, CLOSING_SOON_DAYS, DEFAULT_JOB_SORT, HIRING_KIND_OPTIONS, JOB_APPLY_METHOD, JOB_REASON_LABELS, JOB_SEARCH_LIMITS,
} from '../validators/JobSearch.validator'

/**
 * The routes of the module. The job page carries the job id in the address (`/job?id=12`) so that its link can be shared (PHASE.md D4-7, an exception to
 * rule F-22 for this one route); the Employer page takes its unit in `location.state` as rule F-22 asks. Apply and My Applications belong to the
 * applications module: the pages open them by route only (a module never imports another).
 */
export const JOB_SEARCH_PATHS = Object.freeze({
  find: '/jobs',
  job: '/job',
  employer: '/employer-details',
  saved: '/saved-jobs',
  viewed: '/recently-viewed',
  apply: '/apply-job',
  applicationDetails: '/application-details',
} as const)

/** The query parameter of the job page that holds the job id. */
const JOB_ID_PARAM = 'id'

/** The address of a job page inside the app (`/job?id=12`). */
export const jobPagePath = (id: number): string => `${JOB_SEARCH_PATHS.job}?${JOB_ID_PARAM}=${idToText(id)}`

/** The job id of the job page from its address (`location.search`), or `undefined`. */
export const jobIdFromSearch = (search: string): number | undefined => toPositiveInt(queryParam(search, JOB_ID_PARAM))

/** The full link of a job page to share with another member (`https://host/job?id=12`). */
export const jobShareLink = (origin: string, id: number): string => `${origin}${jobPagePath(id)}`

/** The posting unit the Employer page received in `location.state` (`{ unitKind, unitId }`), or `undefined`. */
export const employerKeyFromState = (state: unknown): EmployerKey | undefined => {
  if (typeof state !== 'object' || state === null || !('unitKind' in state) || !('unitId' in state)) return undefined
  const unitKind = typeof state.unitKind === 'number' ? toPositiveInt(String(state.unitKind)) : undefined
  const unitId = typeof state.unitId === 'number' ? toPositiveInt(String(state.unitId)) : undefined
  return unitKind !== undefined && unitId !== undefined ? { unitKind, unitId } : undefined
}

/** The state the Employer page is opened with. */
export const toEmployerState = (key: EmployerKey): EmployerKey => ({ unitKind: key.unitKind, unitId: key.unitId })

//#region Lists
/** The table state with the page size kept within the API's maximum (50): a larger choice of the pager becomes 50. */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, JOB_SEARCH_LIMITS.pageSizeMax) })

/** The paging of a job list from the table state (at most 50 a page). */
export const toPageQuery = (state: TableState): JobPageQuery => ({ pageNumber: state.pageIndex + 1, pageSize: Math.min(state.pageSize, JOB_SEARCH_LIMITS.pageSizeMax) })

/** The query of the employer's jobs. */
export const toEmployerJobsQuery = (key: EmployerKey, state: TableState): EmployerJobsQuery => ({ ...key, ...toPageQuery(state) })

/** The filters of a new search: none, newest first. */
export const INITIAL_JOB_SEARCH_FILTERS: JobSearchFilters = Object.freeze({
  categoryId: '', employmentTypeIds: [], workplaceTypeIds: [], hiringKind: '', dioceseId: '', postedWithinDays: '', closingSoon: false, sortBy: DEFAULT_JOB_SORT,
})

/** True when any filter differs from a new search (the Clear Filters button is offered). */
export const hasJobFilters = (filters: JobSearchFilters): boolean =>
  filters.categoryId !== '' || filters.employmentTypeIds.length > 0 || filters.workplaceTypeIds.length > 0 || filters.hiringKind !== '' || filters.dioceseId !== ''
  || filters.postedWithinDays !== '' || filters.closingSoon

/** The ids of a multi-select as numbers, each once (a value that is not a positive whole number is left out); `undefined` when none. */
const toIds = (values: readonly string[]): number[] | undefined => {
  const ids = [...new Set(values.flatMap((value) => {
    const id = toPositiveInt(value)
    return id === undefined ? [] : [id]
  }))]
  return ids.length > 0 ? ids : undefined
}

/** The query of Find Jobs: the table state (search, page) and the filters; the search is trimmed and capped at 100 characters. */
export const toJobSearchQuery = (filters: JobSearchFilters, state: TableState): JobSearchQuery => ({
  search: emptyToUndefined(shortenText(emptyToUndefined(state.search) ?? '', JOB_SEARCH_LIMITS.search)),
  categoryId: toPositiveInt(filters.categoryId),
  employmentTypeIds: toIds(filters.employmentTypeIds),
  workplaceTypeIds: toIds(filters.workplaceTypeIds),
  hiringKind: toPositiveInt(filters.hiringKind),
  dioceseId: toPositiveInt(filters.dioceseId),
  postedWithinDays: toPositiveInt(filters.postedWithinDays),
  closingWithinDays: filters.closingSoon ? CLOSING_SOON_DAYS : undefined,
  ...toPageQuery(state),
  sortBy: toPositiveInt(filters.sortBy) ?? (toPositiveInt(DEFAULT_JOB_SORT) ?? 1),
})

/** The options of a lookup filter. */
export const lookupOptions = (items: readonly JobLookup[] | undefined): FieldOption[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The word of a hiring kind (`Diocese`, `Parish`, `School`), or `''`. */
export const hiringKindName = (kind: number): string => HIRING_KIND_OPTIONS.find((option) => option.value === idToText(kind))?.label ?? ''
//#endregion

//#region Job
/** The salary period words of `salaryPer` (1 hour, 2 month, 3 year). */
const SALARY_PER: Readonly<Record<number, string>> = Object.freeze({ 1: 'Hour', 2: 'Month', 3: 'Year' })

/** The salary as one line (`USD 30,000.00 - 40,000.00 Per Year`), or `''` when the job shows none. */
export const salaryText = (job: Pick<JobCard, 'salaryFrom' | 'salaryTo' | 'currencyCode' | 'salaryPer'>): string => {
  const amounts = [job.salaryFrom, job.salaryTo].filter((value): value is number => value !== null).map((value) => formatAmount(value))
  if (amounts.length === 0) return ''
  const period = job.salaryPer === null ? undefined : SALARY_PER[job.salaryPer]
  return [job.currencyCode?.trim() ?? '', amounts.join(' - '), period ? `Per ${period}` : ''].filter((part) => part !== '').join(' ')
}

/** A date or date-time of the API as `18 Nov 2026`, `''` when there is none. */
export const dateText = (value: string | null | undefined): string => {
  const part = isoDatePart(value)
  return part === '' ? '' : formatDate(part)
}

/** The word of an application status (`Applied` ... `Withdrawn`), or `''`. */
export const applicationStatusName = (status: number | null): string => APPLICATION_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of an application status, the same as on My Applications. */
export const applicationStatusTone = (status: number | null): 'neutral' | 'info' | 'success' | 'warning' | 'primary' => {
  if (status === 2) return 'info'
  if (status === 3) return 'success'
  if (status === 4) return 'warning'
  if (status === 5) return 'neutral'
  return 'primary'
}

/** True when the job takes applications on the employer's website. */
export const appliesOnWebsite = (job: Pick<JobPageDetail, 'apply'>): boolean => job.apply.method === JOB_APPLY_METHOD.website

/** The facts of the Overview card of the job page. */
export const jobOverviewFacts = (job: JobPageDetail): JobPageFact[] => [
  { key: 'hiringFor', label: 'Hiring For', value: job.hiringName },
  ...(job.curiaOffice ? [{ key: 'curiaOffice', label: 'Curia Office', value: job.curiaOffice }] : []),
  { key: 'category', label: 'Category', value: job.categoryName },
  { key: 'employmentType', label: 'Employment Type', value: job.employmentTypeName },
  { key: 'openings', label: 'Openings', value: idToText(job.openings) },
  { key: 'workplaceType', label: 'Workplace Type', value: job.workplaceTypeName },
  { key: 'location', label: 'Location', value: job.location },
  { key: 'salary', label: 'Salary', value: salaryText(job) },
  { key: 'experienceLevel', label: 'Experience Level', value: job.experienceLevelName ?? '' },
  { key: 'educationLevel', label: 'Education Level', value: job.educationLevelName ?? '' },
  { key: 'startDate', label: 'Work Start Date', value: dateText(job.startDate) },
  { key: 'closingDate', label: 'Closing Date', value: dateText(job.closingDate) },
  { key: 'postedAt', label: 'Posted', value: dateText(job.postedAt) },
  { key: 'applicants', label: 'Applicants', value: idToText(job.applicantCount) || '0' },
]

/** The facts of the Contact card (the empty ones left out). */
export const jobContactFacts = (job: JobPageDetail): JobPageFact[] =>
  [
    { key: 'contactName', label: 'Contact Name', value: job.contactName ?? '' },
    { key: 'contactEmail', label: 'Contact Email', value: job.contactEmail ?? '' },
    { key: 'contactPhone', label: 'Contact Phone', value: job.contactPhone ?? '' },
  ].filter((fact) => fact.value.trim() !== '')

/** The rich-text parts of the description that hold text (About The Role always). */
export const jobDescriptionParts = (job: JobPageDetail): JobPageFact[] => [
  { key: 'aboutRole', label: 'About The Role', value: job.aboutRole },
  { key: 'responsibilities', label: 'Responsibilities', value: job.responsibilities ?? '' },
  { key: 'requiredQualifications', label: 'Required Qualifications', value: job.requiredQualifications ?? '' },
  { key: 'preferredQualifications', label: 'Preferred Qualifications', value: job.preferredQualifications ?? '' },
  { key: 'benefits', label: 'Benefits', value: job.benefits ?? '' },
].filter((part) => part.key === 'aboutRole' || part.value.trim() !== '')

/** The extension of the job-description file. */
const PDF_EXTENSION = '.pdf'

/** The name the job-description file is saved as: `{descriptionFileTitle}.pdf` (the contract's name). */
export const descriptionFileName = (title: string | null): string => {
  const name = emptyToUndefined(title) ?? 'job-description'
  return name.toLowerCase().endsWith(PDF_EXTENSION) ? name : `${name}${PDF_EXTENSION}`
}

/** The host of the employer's link (`careers.example.org`) for the leaving notice, or the link as sent when it is not an address. */
export const linkHost = (url: string): string => {
  try {
    return new URL(url).host
  } catch {
    return url
  }
}
//#endregion

//#region Jobs for You
/**
 * The chips of the Why You See This line of a Jobs for You row (PHASE.md JP6 D6-11), from the API's reason codes: the matched skills (`3 Of Your Skills`),
 * the job's employment and workplace type when they are in the preferences (`Full Time`, `Remote`), the place (`Your Parish` ... `A Place You Would Work`)
 * and `New`.
 */
export const jobReasonChips = (row: JobForYouCard): JobReasonChip[] => {
  const reasons = row.reasons
  const place = JOB_REASON_LABELS.place[reasons.place]
  return [
    ...(reasons.skillMatches > 0 ? [{ key: 'skills', label: `${idToText(reasons.skillMatches)} ${JOB_REASON_LABELS.skills}` }] : []),
    ...(reasons.employmentType && row.employmentTypeName ? [{ key: 'employmentType', label: row.employmentTypeName }] : []),
    ...(reasons.workplaceType && row.workplaceTypeName ? [{ key: 'workplaceType', label: row.workplaceTypeName }] : []),
    ...(place ? [{ key: 'place', label: place }] : []),
    ...(reasons.isNew ? [{ key: 'new', label: JOB_REASON_LABELS.isNew }] : []),
  ]
}
//#endregion

//#region Share
/** Copies a text to the clipboard; `false` when the browser refuses (no permission or not a secure page). */
export const copyText = async (text: string): Promise<boolean> => {
  try {
    await navigator.clipboard.writeText(text)
    return true
  } catch {
    return false
  }
}
//#endregion
