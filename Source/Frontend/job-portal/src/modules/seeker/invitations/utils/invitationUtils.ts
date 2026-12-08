import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import type { BlockedEmployerQuery, BlockedEmployerRow, DeclineFormValues, InvitationDeclineInput, MyInvitationFilters, MyInvitationQuery, MyInvitationRow } from '../types/Invitation.types'
import { INVITATION_LIMITS, INVITATION_STATUS, INVITATION_STATUS_OPTIONS, SHOW_PENDING } from '../validators/Invitation.validator'

/**
 * The routes of the targets an invitation opens: the job page (`/job?id=`, the JP4 accepted F-22 exception) and Apply (`/apply-job`, the job id in
 * `location.state`) belong to `seeker/job-search` and `seeker/applications`; a module never imports another, so they are named here by route only.
 */
export const INVITATION_PATHS = Object.freeze({ job: '/job', apply: '/apply-job' } as const)

/** The job page of a job (`/job?id=12`). */
export const jobPagePath = (jobId: number): string => `${INVITATION_PATHS.job}?id=${idToText(jobId)}`

/** The HTTP status of an invitation that changed since it was read (409). */
const CONFLICT_STATUS = 409

/** True when a call was refused because the invitation can no longer be changed (409): the page shows the API's message and reads the list again. */
export const isConflict = (error: unknown): boolean => error instanceof ApiError && error.status === CONFLICT_STATUS

/** A UTC instant as display text (`-` when empty). */
export const instantText = (value: string | null | undefined): string => formatUtcDateTime(value)

/** The table state with the page size within the API's maximum (50). */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, INVITATION_LIMITS.pageSizeMax) })

/** The filter of a new list: Pending only. */
export const INITIAL_INVITATION_FILTERS: MyInvitationFilters = Object.freeze({ show: SHOW_PENDING })

/** The query of My Invitations. */
export const toMyInvitationQuery = (filters: MyInvitationFilters, state: TableState): MyInvitationQuery => ({
  pendingOnly: filters.show === SHOW_PENDING,
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, INVITATION_LIMITS.pageSizeMax),
})

/** The query of Blocked Employers. */
export const toBlockedQuery = (state: TableState): BlockedEmployerQuery => ({ pageNumber: state.pageIndex + 1, pageSize: Math.min(state.pageSize, INVITATION_LIMITS.pageSizeMax) })

/** The row id of an invitation. */
export const invitationRowId = (row: MyInvitationRow): string => idToText(row.id)

/** The row id of a blocked employer (kind and id). */
export const blockedRowId = (row: BlockedEmployerRow): string => `${idToText(row.employerKind)}-${idToText(row.employerId)}`

/** The note as its lines (shown as plain text with its line breaks); none when there is no note. */
export const messageLines = (message: string | null): string[] => (message ?? '').split(/\r?\n/)

/** The word of a status (`Pending` ... `Closed`), or `''`. */
export const invitationStatusName = (status: number): string => INVITATION_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of a status. */
export const invitationStatusTone = (status: number): 'primary' | 'success' | 'warning' | 'neutral' => {
  if (status === INVITATION_STATUS.applied) return 'success'
  if (status === INVITATION_STATUS.notInterested) return 'warning'
  if (status === INVITATION_STATUS.closed || status === INVITATION_STATUS.withdrawn) return 'neutral'
  return 'primary'
}

/** The sentence of the Not Interested dialog, fixed words around the API's names (PHASE.md JP7 D7-18). */
export const declineSentence = (row: MyInvitationRow): string => `Tell ${row.employerName} you are not interested in ${row.jobTitle}.`

/** An empty Not Interested form. */
export const EMPTY_DECLINE: DeclineFormValues = Object.freeze({ blockEmployer: false })

/** The body of Not Interested. */
export const toDeclineInput = (id: number, v: DeclineFormValues): InvitationDeclineInput => ({ id, blockEmployer: v.blockEmployer })
