import type { TableState } from '@app/components/dataTable'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import type { NoticeFilters, NoticeQuery, NoticeRow, NoticeTarget } from '../types/Notice.types'
import { NOTICE_KIND, NOTICE_LIMITS } from '../validators/Notice.validator'

/**
 * The routes of the module and of the targets (rule F-22: the ids travel in `location.state`). The targets belong to the `hiring/applicants`,
 * `seeker/applications` and `seeker/job-search` (Alert Jobs, JP6) and `seeker/invitations` (My Invitations, JP7) modules; a module never imports another, so they are named here by route only.
 */
export const NOTICE_PATHS = Object.freeze({ list: '/notices', applicants: '/applicants', applicantDetails: '/applicant-details', applicationDetails: '/application-details', alertJobs: '/job-alert-jobs', invitations: '/invitations' } as const)

/** The filter of a new list: every notice. */
export const INITIAL_NOTICE_FILTERS: NoticeFilters = Object.freeze({ unreadOnly: '' })

/** The table state with the page size within the API's maximum (50). */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, NOTICE_LIMITS.pageSizeMax) })

/** The query of the list. */
export const toNoticeQuery = (filters: NoticeFilters, state: TableState): NoticeQuery => ({
  unreadOnly: filters.unreadOnly === 'true' ? true : undefined,
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, NOTICE_LIMITS.pageSizeMax),
})

/** The row id of the table. */
export const noticeRowId = (row: NoticeRow): string => idToText(row.id)

/** A UTC instant as display text. */
export const noticeTimeText = (value: string): string => formatUtcDateTime(value)

/**
 * Where a notice leads: for a poster the job's Applicants (kind 1) or the Applicant Details; for a Job Seeker the jobs of the alert (kind 9, JP6), My
 * Invitations (kind 10, JP7) or the application details; `undefined` when it
 * names no target. A target the account can no longer reach answers its own 404 on that page (D5-11).
 */
export const noticeTarget = (notice: NoticeRow, isPoster: boolean): NoticeTarget | undefined => {
  if (notice.kind === NOTICE_KIND.invitation) return { path: NOTICE_PATHS.invitations }
  if (notice.kind === NOTICE_KIND.newAlertJobs) return notice.jobAlertId ? { path: NOTICE_PATHS.alertJobs, state: { id: notice.jobAlertId } } : undefined
  if (isPoster && notice.kind === NOTICE_KIND.newApplications && notice.jobId !== null) return { path: NOTICE_PATHS.applicants, state: { jobId: notice.jobId } }
  if (notice.applicationId === null) return undefined
  return { path: isPoster ? NOTICE_PATHS.applicantDetails : NOTICE_PATHS.applicationDetails, state: { id: notice.applicationId } }
}
