import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { CertificateApprovalQuery, CertificateApprovalStatus, CertificateDecision, CertificateDecisionInput } from '../types/CertificateApproval.types'

/** The status filter of the grid: '' every status, else the status number. */
export const CERTIFICATE_APPROVAL_STATUS_FILTERS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Rejected' },
  { value: '4', label: 'Viewed' },
  { value: '5', label: 'Canceled' },
  { value: '6', label: 'Returned For Correction' },
])

/** The statuses as numbers, to read a filter value. */
const STATUSES: readonly CertificateApprovalStatus[] = [1, 2, 3, 4, 5, 6]

/** The roles that may reissue a certificate (decision F10: Admin and Pastor); the API checks it again. */
export const CERTIFICATE_REISSUE_ROLES: readonly number[] = Object.freeze([1, 6])

/** The query of the grid from the table state and the status filter. */
export const toCertificateApprovalQuery = (state: TableState, status: string): CertificateApprovalQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: STATUSES.find((value) => value === toPositiveInt(status)),
})

/** The tone of the status badge. */
export const certificateApprovalStatusTone = (status: CertificateApprovalStatus): BadgeTone =>
  status === 1 || status === 6 ? 'warning' : status === 2 ? 'success' : status === 3 ? 'danger' : status === 4 ? 'info' : 'neutral'

/** The label of the status badge. */
export const certificateApprovalStatusLabel = (status: CertificateApprovalStatus): string =>
  status === 1 ? 'Pending' : status === 2 ? 'Approved' : status === 3 ? 'Rejected' : status === 4 ? 'Viewed' : status === 6 ? 'Returned For Correction' : 'Canceled'

/** The label of a history action. */
export const certificateApprovalHistoryActionLabel = (action: number): string =>
  ['', 'Requested', 'Approved', 'Rejected', 'Viewed', 'Reissued', 'Canceled', 'View Released', 'Returned For Correction', 'Resubmitted'][action] ?? '-'

/** The title and the confirm label of the decision dialog. */
export const certificateDecisionTitle = (decision: CertificateDecision): string =>
  decision === 'approve' ? 'Approve Certificate' : decision === 'reject' ? 'Reject Certificate' : decision === 'return' ? 'Return For Correction' : 'Reissue Certificate'

/** The decision the API expects from the dialog (an empty note is left out). */
export const toCertificateDecisionInput = (itemId: number, note: string): CertificateDecisionInput => ({ itemId, note: emptyToUndefined(note.trim()) })
