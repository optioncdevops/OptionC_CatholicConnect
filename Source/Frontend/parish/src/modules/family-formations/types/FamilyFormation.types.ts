import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The status of a formation request (Parish API `FamilyFormationState`): 1 Pending Partner, 2 Pending Destination, 3 Rejected, 4 Canceled, 5 Completed. */
export type FamilyFormationStatus = 1 | 2 | 3 | 4 | 5

/** The list of the grid (Parish API `FamilyFormationBox`): 1 the requests awaiting the parish, 2 every request involving it. */
export type FamilyFormationBox = 1 | 2

/** The columns every request row carries. */
export interface FamilyFormationBase {
  id: number
  code: string
  familyName: string
  newFamilyCode: string | null
  newFamilyId: number | null
  destinationParishName: string
  destinationDioceseName: string
  status: FamilyFormationStatus
  statusName: string
  requestedAt: string
  effectiveOn: string | null
  requestedByName: string | null
  partnerDecidedByName: string | null
  destinationDecidedByName: string | null
  isMyTurn: boolean
  canCancel: boolean
}

/** One row of the grid and of the History tab (`GetFamilyFormations`): both members with their previous families and parishes. */
export interface FamilyFormationRow extends FamilyFormationBase {
  firstMemberName: string
  firstPreviousFamilyName: string
  firstPreviousParishName: string
  secondMemberName: string
  secondPreviousFamilyName: string
  secondPreviousParishName: string
}

/** The request of the details dialog. */
export interface FamilyFormationRequest extends FamilyFormationBase {
  requestingParishId: number
  requestingParishName: string
  partnerParishId: number
  partnerParishName: string
  destinationParishId: number
  homePhone: string
  email: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  stateName: string | null
  zipCode: string
  countryId: number
  countryName: string | null
  headMemberId: number
  proposedOn: string | null
  remarks: string | null
  partnerDecidedAt: string | null
  partnerNote: string | null
  destinationDecidedAt: string | null
  destinationNote: string | null
  needsFamilyCode: boolean
}

/** One member of a request (the XRef). */
export interface FamilyFormationMember {
  seq: number
  memberId: number
  code: string
  fullName: string
  previousFamilyId: number
  previousFamilyCode: string
  previousFamilyName: string
  previousParishId: number
  previousParishName: string
  relationshipTypeId: number
  relationshipName: string
  isHeadOfPreviousFamily: boolean
}

/** One action of the history of a request. */
export interface FamilyFormationAction {
  id: number
  action: number
  note: string | null
  byName: string | null
  at: string
}

/** The details of a request (`GetFamilyFormation`). */
export interface FamilyFormationDetail {
  request: FamilyFormationRequest
  members: FamilyFormationMember[]
  history: FamilyFormationAction[]
}

/** A member of the parish who may take part (`GetFamilyFormationCandidates`): the member, the family and whether the member heads it. */
export interface FamilyFormationCandidate {
  id: number
  code: string
  fullName: string
  dateOfBirth: string
  familyId: number
  familyCode: string
  familyName: string
  relationshipName: string
  isHead: boolean
}

/** The member of another parish the lookup found (`FindFamilyFormationPartner`): only what confirms the person. */
export interface FamilyFormationPartner {
  id: number
  fullName: string
  familyName: string
  parishId: number
  parishName: string
  dioceseName: string
}

/** A parish of the partner picker (`GetFamilyFormationParishes`). */
export interface FamilyFormationParish {
  id: number
  name: string
  dioceseName: string
  city: string | null
}

/** An active household of the parish (`GetFamilyFormationHouseholds`). */
export interface FamilyFormationHousehold {
  id: number
  code: string
  name: string
}

/** A relationship of the new family (`GetFamilyFormationOptions`). */
export interface FamilyFormationRelationship {
  id: number
  name: string
  isHeadEligible: boolean
}

/** The lists of the request form (`GetFamilyFormationOptions`). */
export interface FamilyFormationOptions {
  relationships: FamilyFormationRelationship[]
  countries: { countryId: number; countryName: string; hasStates: boolean }[]
  states: { stateId: number; countryId: number; stateName: string }[]
  setting: { parishCountryId: number; parishStateId: number | null }
}

/** The query of the grid. */
export interface FamilyFormationQuery extends PageQuery {
  box: FamilyFormationBox
  status?: FamilyFormationStatus
}

/** The partner lookup: the parish, the Member Reference and the date of birth together. */
export interface FamilyFormationPartnerQuery {
  parishId: number
  memberCode: string
  dateOfBirth: string
}

/** The body of a new request (`SaveFamilyFormation`). */
export interface FamilyFormationInput {
  firstMemberId: number
  secondMemberId: number
  secondMemberCode?: string
  secondMemberDateOfBirth?: string
  firstRelationshipTypeId: number
  secondRelationshipTypeId: number
  headMemberId: number
  destinationParishId: number
  familyName: string
  homePhone: string
  email: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
  proposedOn?: string
  remarks?: string
}

/** A cancel. */
export interface FamilyFormationItemInput {
  id: number
}

/** A rejection (the reason is required). */
export interface FamilyFormationRejectInput {
  id: number
  note?: string
}

/** An approval: the optional note, and for the destination the family code (manual codes) and an optional household. */
export interface FamilyFormationApprovalInput extends FamilyFormationRejectInput {
  newFamilyCode?: string
  householdId?: number
}

/** Where the second member is: in the caller's parish or in another parish. */
export type FamilyFormationPartnerPlace = 'same' | 'other'

/** The fields of the request form; ids as text, dates as `yyyy-MM-dd`. */
export interface FamilyFormationFormValues {
  firstMemberId: string
  partnerPlace: FamilyFormationPartnerPlace
  secondMemberId: string
  partnerParishId: string
  partnerCode: string
  partnerDateOfBirth: string
  firstRelationshipTypeId: string
  secondRelationshipTypeId: string
  head: 'first' | 'second'
  destination: 'mine' | 'partner'
  familyName: string
  homePhone: string
  email: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  proposedOn: string
  remarks: string
}

/** The fields of the decision dialog. */
export interface FamilyFormationDecisionFormValues {
  note: string
  newFamilyCode: string
  householdId: string
}
