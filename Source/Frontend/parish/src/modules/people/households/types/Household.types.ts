import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the households grid (`Household/GetHouseholds`). */
export interface HouseholdRow {
  id: number
  code: string
  name: string
  /** The Head of Household, or null when the household has no valid head. */
  headName: string | null
  familyCount: number
  memberCount: number
  addressLine1: string
  city: string
  stateName: string | null
  isActive: boolean
}

/** The household of the details page and the edit form (`Household/GetHousehold`, `household`). */
export interface Household extends HouseholdRow {
  headMemberId: number | null
  headFamilyName: string | null
  addressLine2: string | null
  stateId: number | null
  zipCode: string
  countryId: number
  countryName: string
  /** ISO date, or null while active. */
  inactiveOn: string | null
  createdAt: string
}

/** A family that may join a household (`Household/GetHouseholdFamilyChoices`): live, active and in no household. */
export interface HouseholdFamilyChoice {
  id: number
  code: string
  name: string
  headName: string | null
  memberCount: number
}

/** A current family of a household (`Household/GetHousehold`, `families`). */
export interface HouseholdFamily extends HouseholdFamilyChoice {
  isActive: boolean
  /** ISO date the family joined. */
  startedOn: string
}

/** A member who may become Head of Household (`Household/GetHouseholdHeadCandidates`). */
export interface HouseholdHeadCandidate {
  id: number
  fullName: string
  familyId: number
  familyName: string
  relationshipName: string
}

/** A member of the current families (`Household/GetHousehold`, `members`, the Head of Household first). */
export interface HouseholdMember extends HouseholdHeadCandidate {
  isFamilyHead: boolean
  isHouseholdHead: boolean
  isActive: boolean
}

/** Why a family left a household: 1 removed by a user, 2 transferred to another parish, 3 deleted. */
export type HouseholdEndReason = 1 | 2 | 3

/** One period a family belonged to the household (`Household/GetHousehold`, `history`). */
export interface HouseholdHistory {
  id: number
  familyId: number
  familyCode: string
  familyName: string
  startedOn: string
  endedOn: string | null
  endReason: HouseholdEndReason | null
  reason: string | null
}

/** The details page (`Household/GetHousehold`). */
export interface HouseholdDetail {
  household: Household
  families: HouseholdFamily[]
  members: HouseholdMember[]
  history: HouseholdHistory[]
}

/** A country of the form; `hasStates` says a state is required. */
export interface HouseholdCountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the form with its country. */
export interface HouseholdStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The lists of the household form (`Household/GetHouseholdOptions`). */
export interface HouseholdOptions {
  countries: HouseholdCountryOption[]
  states: HouseholdStateOption[]
  setting: { parishCountryId: number; parishStateId: number | null }
}

/** Query of the grid: the page, the sort (the column ids are the keys the API whitelists), the search and the status filter. */
export interface HouseholdQuery extends PageQuery {
  isActive?: boolean
}

/** Query of the Head of Household choices: the families of the form and, for an existing household, its current families. */
export interface HouseholdHeadCandidateQuery {
  householdId?: number
  familyIds: number[]
}

/** The values of the add and edit form (the selects hold text; the head only on an add). */
export interface HouseholdFormValues {
  name: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  headMemberId: string
}

/** The name and the address both calls send. */
export interface HouseholdBaseInput {
  name: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
}

/** The body of an add (`Household/SaveHousehold`). */
export interface HouseholdInput extends HouseholdBaseInput {
  familyIds: number[]
  headMemberId: number
}

/** The body of an update (`Household/UpdateHousehold`). */
export interface HouseholdUpdateInput extends HouseholdBaseInput {
  id: number
}

/** The body of Associate Family (`Household/AssociateHouseholdFamily`). */
export interface HouseholdFamilyInput {
  householdId: number
  familyId: number
}

/** The body of Remove Family Association (`Household/RemoveHouseholdFamily`). */
export interface HouseholdFamilyRemoveInput extends HouseholdFamilyInput {
  reason: string
}

/** The body of Change Head Of Household (`Household/ChangeHouseholdHead`). */
export interface HouseholdHeadChangeInput {
  householdId: number
  memberId: number
}

/** The body of Activate and Deactivate (`Household/SetHouseholdStatus`). */
export interface HouseholdStatusInput {
  householdId: number
  isActive: boolean
}

/** The values of the Associate Family dialog. */
export interface HouseholdAssociateFormValues {
  familyId: string
}

/** The values of the Remove Family Association dialog. */
export interface HouseholdRemoveFormValues {
  reason: string
}

/** The values of the Change Head Of Household dialog. */
export interface HouseholdHeadChangeFormValues {
  memberId: string
}
