import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The status of a transfer request (Parish API `FamilyTransferState`): 1 Pending Source, 2 Pending Destination, 3 Returned, 4 Rejected, 5 Canceled, 6 Completed. */
export type FamilyTransferStatus = 1 | 2 | 3 | 4 | 5 | 6

/** The list of the grid (Parish API `FamilyTransferBox`): 1 the requests the parish sends, 2 the requests it receives. */
export type FamilyTransferBox = 1 | 2

/** The columns every request carries. */
export interface FamilyTransferBase {
  id: number
  code: string
  fromParishName: string
  fromDioceseName: string
  toParishName: string
  toDioceseName: string
  reason: string
  proposedOn: string | null
  status: FamilyTransferStatus
  statusName: string
  requestedAt: string
  effectiveOn: string | null
}

/** One request of the grid (`GetFamilyTransfers`). */
export interface FamilyTransferRow extends FamilyTransferBase {
  familyId: number
  familyCode: string
  familyName: string
  headName: string | null
  requestedByName: string | null
}

/** The request of the details dialog. */
export interface FamilyTransferRequest extends FamilyTransferRow {
  fromParishId: number
  toParishId: number
  remarks: string | null
  sourceDecidedAt: string | null
  sourceDecidedByName: string | null
  sourceNote: string | null
  destinationDecidedAt: string | null
  destinationDecidedByName: string | null
  destinationNote: string | null
  isRequester: boolean
}

/** One member the request moves. */
export interface FamilyTransferMember {
  id: number
  code: string
  fullName: string
  relationshipName: string
  isHead: boolean
  isActive: boolean
  isArchived: boolean
}

/** One action of the history of a request. */
export interface FamilyTransferAction {
  id: number
  action: number
  note: string | null
  byName: string | null
  at: string
}

/** The details of a request (`GetFamilyTransfer`): the request, its members and its history. */
export interface FamilyTransferDetail {
  request: FamilyTransferRequest
  members: FamilyTransferMember[]
  history: FamilyTransferAction[]
}

/** One parish a family may move to (`GetFamilyTransferDestinations`). */
export interface FamilyTransferDestination {
  id: number
  name: string
  dioceseName: string
  city: string | null
}

/** The query of the grid. */
export interface FamilyTransferQuery extends PageQuery {
  box: FamilyTransferBox
  status?: FamilyTransferStatus
}

/** The body of the correction of a returned request (`UpdateFamilyTransfer`). */
export interface FamilyTransferUpdateInput {
  id: number
  toParishId: number
  reason: string
  proposedOn?: string
  remarks?: string
}

/** The body of a cancel. */
export interface FamilyTransferItemInput {
  id: number
}

/** An approval or an acceptance (the note is optional), a return or a rejection (the reason is required). */
export interface FamilyTransferDecisionInput {
  id: number
  note?: string
}

/** What the decision dialog does. */
export type FamilyTransferDecision = 'approve' | 'return' | 'reject' | 'accept'

/** The field of the decision dialog. */
export interface FamilyTransferDecisionFormValues {
  note: string
}

/** The fields of the correction dialog: the destination as id text and the proposed date as `yyyy-MM-dd`. */
export interface FamilyTransferFormValues {
  toParishId: string
  reason: string
  proposedOn: string
  remarks: string
}
