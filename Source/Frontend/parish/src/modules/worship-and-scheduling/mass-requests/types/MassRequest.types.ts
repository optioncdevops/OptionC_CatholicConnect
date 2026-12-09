import type { PageQuery } from '@app/api/unwrapEnvelope'

/** Who asks for a mass (`MassRequestKind`, the legacy RequestBy ids): 1 Family, 2 Visitor, 3 Member. */
export type MassRequestKind = 1 | 2 | 3

/** The status of a mass request (`MassRequestStatus`): 1 Requested, 2 Approved, 3 Rejected. */
export type MassRequestStatus = 1 | 2 | 3

/** One row of the Mass Requests list (`MassRequestListResult`). */
export interface MassRequestRow {
  id: number
  churchId: number
  churchName: string
  requesterKind: MassRequestKind
  familyId?: number | null
  familyName?: string | null
  memberId?: number | null
  firstName: string
  lastName: string
  requesterName: string
  email: string
  mobile: string
  dedicatedTo?: string | null
  intention: string
  firstChoiceDate: string
  secondChoiceDate?: string | null
  status: MassRequestStatus
  paymentAmount?: number | null
  decisionReason?: string | null
  requestedAt: string
  decidedAt?: string | null
}

/** One mass request with its detail columns (`MassRequestResult`). */
export interface MassRequest extends MassRequestRow {
  additionalInformation?: string | null
  decidedByName?: string | null
}

/** A church of the options (the API answers the parish first, then its mission parishes); the Parish app offers the parish only. */
export interface MassRequestChurch {
  id: number
  name: string
}

/** The own member of a parishioner of role 10 (`MassRequestOwnMemberResult`). */
export interface MassRequestOwnMember {
  memberId: number
  familyId: number
  familyName: string
  firstName: string
  lastName: string
  email?: string | null
  mobile: string
}

/** The lists of the form (`MassRequestOptionsResult`): the churches, the member view (role 10) and that caller's own member. */
export interface MassRequestOptions {
  churches: MassRequestChurch[]
  isMemberView: boolean
  ownMember?: MassRequestOwnMember | null
}

/** One member of the member picker (`MassRequestMemberResult`). */
export interface MassRequestMember {
  id: number
  code: string
  firstName: string
  lastName: string
  familyId: number
  familyName: string
  email?: string | null
  mobile: string
}

/** The body of an add (`MassRequestDTO`); the parish, the caller and the role are the token's. */
export interface MassRequestInput {
  churchId?: number
  requesterKind: MassRequestKind
  familyId?: number
  memberId?: number
  firstName?: string
  lastName?: string
  email?: string
  mobile?: string
  dedicatedTo?: string
  intention: string
  firstChoiceDate: string
  secondChoiceDate?: string
  additionalInformation?: string
}

/** The body of an update (`MassRequestUpdateDTO`). */
export interface MassRequestUpdateInput extends MassRequestInput {
  id: number
}

/** The body of an approval (`MassRequestApproveDTO`). */
export interface MassRequestApproveInput {
  id: number
  paymentAmount: number
}

/** The body of a rejection (`MassRequestRejectDTO`). */
export interface MassRequestRejectInput {
  id: number
  reason: string
}

/** The query of one page of the list (`MassRequestQueryDTO`): the paging, the search, the sort and the filters (the church filter of the API is not used: the Parish app offers the parish only). */
export interface MassRequestQuery extends PageQuery {
  status?: MassRequestStatus
  fromDate?: string
  toDate?: string
}

/** The values of the mass request form; the selects and the radio hold text. */
export interface MassRequestFormValues {
  requesterKind: string
  memberId: string
  churchId: string
  firstName: string
  lastName: string
  email: string
  mobile: string
  dedicatedTo: string
  intention: string
  firstChoiceDate: string
  secondChoiceDate: string
  additionalInformation: string
}

/** The values of the Approve dialog. */
export interface MassRequestApproveFormValues {
  paymentAmount: string
}

/** The values of the Reject dialog. */
export interface MassRequestRejectFormValues {
  reason: string
}
