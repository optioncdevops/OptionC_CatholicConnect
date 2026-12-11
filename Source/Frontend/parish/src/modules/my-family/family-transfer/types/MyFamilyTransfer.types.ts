import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The status of a transfer request (Parish API `FamilyTransferState`): 1 Pending Source, 2 Pending Destination, 3 Returned, 4 Rejected, 5 Canceled, 6 Completed. */
export type MyFamilyTransferStatus = 1 | 2 | 3 | 4 | 5 | 6

/** One request of the member's own family (`GetMyFamilyTransfers`). */
export interface MyFamilyTransferRow {
  id: number
  code: string
  fromParishName: string
  fromDioceseName: string
  toParishName: string
  toDioceseName: string
  reason: string
  proposedOn: string | null
  status: MyFamilyTransferStatus
  statusName: string
  requestedAt: string
  effectiveOn: string | null
  sourceNote: string | null
  destinationNote: string | null
  isRequester: boolean
}

/** The request of the details dialog (`GetMyFamilyTransfer`). */
export interface MyFamilyTransferRequest extends MyFamilyTransferRow {
  familyId: number
  familyCode: string
  familyName: string
  headName: string | null
  requestedByName: string | null
  toParishId: number
  remarks: string | null
  sourceDecidedAt: string | null
  sourceDecidedByName: string | null
  destinationDecidedAt: string | null
  destinationDecidedByName: string | null
}

/** One member the request moves. */
export interface MyFamilyTransferMember {
  id: number
  code: string
  fullName: string
  relationshipName: string
  isHead: boolean
  isActive: boolean
  isArchived: boolean
}

/** One action of the history of a request. */
export interface MyFamilyTransferAction {
  id: number
  action: number
  note: string | null
  byName: string | null
  at: string
}

/** The details of a request: the request, its members and its history. */
export interface MyFamilyTransferDetail {
  request: MyFamilyTransferRequest
  members: MyFamilyTransferMember[]
  history: MyFamilyTransferAction[]
}

/** One parish the family may move to (`GetMyFamilyTransferDestinations`). */
export interface MyFamilyTransferDestination {
  id: number
  name: string
  dioceseName: string
  city: string | null
}

/** The query of the destination search. */
export type MyFamilyTransferDestinationQuery = PageQuery

/** The body of a new request (`SaveMyFamilyTransfer`); the family is the signed-in member's own. */
export interface MyFamilyTransferInput {
  toParishId: number
  reason: string
  proposedOn?: string
  remarks?: string
}

/** The body of the correction of a returned request (`UpdateMyFamilyTransfer`). */
export interface MyFamilyTransferUpdateInput extends MyFamilyTransferInput {
  id: number
}

/** The body of a cancel. */
export interface MyFamilyTransferItemInput {
  id: number
}

/** The fields of the request dialog: the destination as id text and the proposed date as `yyyy-MM-dd`. */
export interface MyFamilyTransferFormValues {
  toParishId: string
  reason: string
  proposedOn: string
  remarks: string
}
