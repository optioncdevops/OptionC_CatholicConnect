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

/** One row of the grid and of the History tab (`GetFamilyFormations`): the members' names in the order of the request ("; " between) and their count. */
export interface FamilyFormationRow extends FamilyFormationBase {
  memberNames: string
  memberCount: number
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

/**
 * A member who may take part, of any age: of this parish (`GetFamilyFormationCandidates`) or of the other parish (`FindFamilyFormationPartnerCandidates`,
 * without the date of birth); the member, the family, whether the member heads it and whether the member is an adult (only an adult heads the new family).
 */
export interface FamilyFormationCandidate {
  id: number
  code: string
  fullName: string
  dateOfBirth: string | null
  familyId: number
  familyCode: string
  familyName: string
  relationshipName: string
  isHead: boolean
  isAdult: boolean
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

/** The member picker of the other parish: the parish and the paging and search (a POST: only a role that may request sees another parish's members). */
export interface FamilyFormationPartnerCandidateQuery extends PageQuery {
  parishId: number
}

/** A member of a new request and the relationship in the new family. */
export interface FamilyFormationMemberInput {
  memberId: number
  relationshipTypeId: number
}

/** The body of a new request (`SaveFamilyFormation`): 1 to 20 members of this parish and at most one other parish (`partnerParishId`). */
export interface FamilyFormationInput {
  members: FamilyFormationMemberInput[]
  partnerParishId?: number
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

/** Where a member is: in the caller's parish or in the other parish. */
export type FamilyFormationMemberPlace = 'mine' | 'partner'

/** A member added to the request form, with what the grid and the head picker show. */
export interface FamilyFormationMemberFormRow {
  memberId: string
  relationshipTypeId: string
  relationshipName: string
  fullName: string
  label: string
  place: FamilyFormationMemberPlace
  parishId: string
  parishName: string
  isAdult: boolean
}

/** The fields of the request form; ids as text, dates as `yyyy-MM-dd`. The `pick` fields are the add-member row and are not sent. */
export interface FamilyFormationFormValues {
  partnerParishId: string
  pickPlace: FamilyFormationMemberPlace
  pickMemberId: string
  pickRelationshipTypeId: string
  members: FamilyFormationMemberFormRow[]
  headMemberId: string
  destination: FamilyFormationMemberPlace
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
