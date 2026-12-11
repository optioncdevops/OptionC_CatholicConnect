import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FamilyTransferBox, FamilyTransferDecision, FamilyTransferDecisionInput, FamilyTransferDestination, FamilyTransferFormValues, FamilyTransferQuery, FamilyTransferRequest,
  FamilyTransferStatus, FamilyTransferUpdateInput,
} from '../types/FamilyTransfer.types'

/** The list filter of the grid: the requests the parish sends or receives. */
export const FAMILY_TRANSFER_BOXES: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Outgoing Requests' },
  { value: '2', label: 'Incoming Requests' },
])

/** The status filter of the grid: '' every status, else the status number. */
export const FAMILY_TRANSFER_STATUS_FILTERS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Pending Source Parish Approval' },
  { value: '2', label: 'Pending Destination Parish Approval' },
  { value: '3', label: 'Returned For Correction' },
  { value: '4', label: 'Rejected' },
  { value: '5', label: 'Canceled' },
  { value: '6', label: 'Completed' },
])

/** The statuses and the boxes as numbers, to read a filter value. */
const STATUSES: readonly FamilyTransferStatus[] = [1, 2, 3, 4, 5, 6]
const BOXES: readonly FamilyTransferBox[] = [1, 2]

/** The query of the grid from the table state and the two filters (an unknown box reads as Outgoing). */
export const toFamilyTransferQuery = (state: TableState, box: string, status: string): FamilyTransferQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  box: BOXES.find((value) => value === toPositiveInt(box)) ?? 1,
  status: STATUSES.find((value) => value === toPositiveInt(status)),
})

/** The tone of the status badge. */
export const familyTransferStatusTone = (status: FamilyTransferStatus): BadgeTone =>
  status === 1 || status === 2 ? 'warning' : status === 3 ? 'info' : status === 4 ? 'danger' : status === 6 ? 'success' : 'neutral'

/** The label of a history action. */
export const familyTransferActionLabel = (action: number): string =>
  ['', 'Requested', 'Resubmitted', 'Approved By Source Parish', 'Returned For Correction', 'Rejected', 'Canceled', 'Accepted (Completed)'][action] ?? '-'

/** The title of the decision dialog. */
export const familyTransferDecisionTitle = (decision: FamilyTransferDecision): string =>
  decision === 'approve' ? 'Approve Transfer' : decision === 'return' ? 'Return Transfer' : decision === 'reject' ? 'Reject Transfer' : 'Accept Transfer'

/** The label of the confirm button of the decision dialog. */
export const familyTransferDecisionLabel = (decision: FamilyTransferDecision): string =>
  decision === 'approve' ? 'Approve' : decision === 'return' ? 'Return' : decision === 'reject' ? 'Reject' : 'Accept'

/** The decision the API expects from the dialog (an empty note is left out). */
export const toFamilyTransferDecisionInput = (id: number, note: string): FamilyTransferDecisionInput => ({ id, note: emptyToUndefined(note.trim()) })

/** The label of a destination in the picker. */
export const familyTransferDestinationLabel = (destination: FamilyTransferDestination): string =>
  destination.city ? `${destination.name}, ${destination.city} (${destination.dioceseName})` : `${destination.name} (${destination.dioceseName})`

/** The correction dialog filled from the request. */
export const toFamilyTransferFormValues = (request: FamilyTransferRequest): FamilyTransferFormValues => ({
  toParishId: idToText(request.toParishId),
  reason: request.reason,
  proposedOn: isoDatePart(request.proposedOn),
  remarks: request.remarks ?? '',
})

/** The body of the correction (blank optional fields are left out). */
export const toFamilyTransferUpdateInput = (id: number, values: FamilyTransferFormValues): FamilyTransferUpdateInput => ({
  id,
  toParishId: toPositiveInt(values.toParishId) ?? 0,
  reason: values.reason.trim(),
  proposedOn: emptyToUndefined(values.proposedOn),
  remarks: emptyToUndefined(values.remarks.trim()),
})
