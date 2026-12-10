import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { MyFamilyTransferDestination, MyFamilyTransferFormValues, MyFamilyTransferInput, MyFamilyTransferRequest, MyFamilyTransferRow, MyFamilyTransferStatus } from '../types/MyFamilyTransfer.types'

/** A new request dialog: nothing chosen. */
export const EMPTY_MY_FAMILY_TRANSFER: MyFamilyTransferFormValues = Object.freeze({ toParishId: '', reason: '', proposedOn: '', remarks: '' })

/** True while a request is open (pending at either parish or returned): the family may then not ask again (one active request per family). */
export const isActiveMyFamilyTransfer = (row: MyFamilyTransferRow): boolean => row.status === 1 || row.status === 2 || row.status === 3

/** The tone of the status badge. */
export const myFamilyTransferStatusTone = (status: MyFamilyTransferStatus): BadgeTone =>
  status === 1 || status === 2 ? 'warning' : status === 3 ? 'info' : status === 4 ? 'danger' : status === 6 ? 'success' : 'neutral'

/** The label of a history action. */
export const myFamilyTransferActionLabel = (action: number): string =>
  ['', 'Requested', 'Resubmitted', 'Approved By Source Parish', 'Returned For Correction', 'Rejected', 'Canceled', 'Accepted (Completed)'][action] ?? '-'

/** The label of a destination in the picker. */
export const myFamilyTransferDestinationLabel = (destination: MyFamilyTransferDestination): string =>
  destination.city ? `${destination.name}, ${destination.city} (${destination.dioceseName})` : `${destination.name} (${destination.dioceseName})`

/** The latest note of a parish on a request (the destination's when it decided last). */
export const myFamilyTransferParishNote = (row: MyFamilyTransferRow): string | null => row.destinationNote ?? row.sourceNote

/** The dialog filled from a returned request. */
export const toMyFamilyTransferFormValues = (request: MyFamilyTransferRequest): MyFamilyTransferFormValues => ({
  toParishId: idToText(request.toParishId),
  reason: request.reason,
  proposedOn: isoDatePart(request.proposedOn),
  remarks: request.remarks ?? '',
})

/** The body of a request or a correction (blank optional fields are left out). */
export const toMyFamilyTransferInput = (values: MyFamilyTransferFormValues): MyFamilyTransferInput => ({
  toParishId: toPositiveInt(values.toParishId) ?? 0,
  reason: values.reason.trim(),
  proposedOn: emptyToUndefined(values.proposedOn),
  remarks: emptyToUndefined(values.remarks.trim()),
})
