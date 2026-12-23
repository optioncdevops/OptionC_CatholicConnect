import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the families grid (`Family/GetFamilies`). */
export interface FamilyRow {
  id: number
  code: string
  name: string
  homePhone: string
  headName: string
  memberCount: number
  registeredOn: string
  isActive: boolean
}

/** One family for the edit form (`Family/GetFamily`, `family`): every column with the names of the head, the base community, the states and the countries. */
export interface Family {
  id: number
  code: string
  name: string
  homePhone: string
  email: string
  headMemberId: number | null
  headName: string
  registeredOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  stateName: string | null
  zipCode: string
  countryId: number
  countryName: string
  isMailingSameAsPhysical: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingStateName: string | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  mailingCountryName: string | null
  isActive: boolean
  inactiveOn: string | null
}

/** One member of the family as the family form lists it (`Family/GetFamily`, `members`, the head first). */
export interface FamilyMemberRow {
  id: number
  code: string
  fullName: string
  dateOfBirth: string
  relationshipTypeId: number
  relationshipName: string
  mobile: string
  isActive: boolean
  isArchived: boolean
  hasPortalAccess: boolean
  isHead: boolean
}

/** The answer of `Family/GetFamily`: the family and its members in one call. */
export interface FamilyDetail {
  family: Family
  members: FamilyMemberRow[]
}

/** A lookup row of the selects (base community, prefix, ethnicity, relationship). */
export interface LookupOption {
  id: number
  name: string
}

/** A blood group of the Add Member dialog (`Family/GetFamilyOptions`): the code shown in the select and the name. */
export interface BloodGroupOption {
  id: number
  code: string
  name: string
}

/** A country of the form (`Family/GetFamilyOptions`); `hasStates` says a state is required. */
export interface CountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the form with its country (`Family/GetFamilyOptions`). */
export interface StateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The code setting and the defaults of a new family (`Family/GetFamilyOptions`, `setting`): with automatic codes the Id fields are hidden on an add. */
export interface FamilySetting {
  isAutoCode: boolean
  familyCodePrefix: string | null
  memberCodePrefix: string | null
  parishCountryId: number
  parishStateId: number | null
}

/** The answer of `Family/GetFamilyOptions`: the lists of the family form and the Add Member dialog in one call. */
export interface FamilyOptions {
  countries: CountryOption[]
  states: StateOption[]
  setting: FamilySetting
  prefixes: LookupOption[]
  ethnicities: LookupOption[]
  bloodGroups: BloodGroupOption[]
  relationshipTypes: LookupOption[]
}

/** One active household of the parish the Add Family form may join a new family to (`Family/GetFamilyHouseholds`, script 885), with its address (script 952). */
export interface FamilyHousehold {
  id: number
  code: string
  name: string
  addressLine1: string
  addressLine2?: string | null
  city: string
  stateId?: number | null
  zipCode: string
  countryId: number
}

/** The physical address fields of the family form that a chosen household fills. */
export type FamilyAddressValues = Pick<FamilyFormValues, 'addressLine1' | 'addressLine2' | 'city' | 'countryId' | 'stateId' | 'zipCode'>

/** The query of the grid: the shared paging, search (prefix of the code or name) and sort (`code`, `name`, `headName`, `registeredOn`, `status`). */
export type FamilyQuery = PageQuery

/** The family fields an add and an update both send (`Family/SaveFamily`, `Family/UpdateFamily`). */
export interface FamilyBaseInput {
  name: string
  homePhone: string
  email: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
  isMailingSameAsPhysical: boolean
  mailingAddressLine1?: string
  mailingAddressLine2?: string
  mailingCity?: string
  mailingStateId?: number
  mailingZipCode?: string
  mailingCountryId?: number
  isActive: boolean
}

/** One member of a new family (the Add Member dialog): the essential profile and the optional sign-in access. */
export interface FamilyMemberInput {
  code?: string
  prefixId?: number
  firstName: string
  middleName?: string
  lastName: string
  dateOfBirth: string
  gender: number
  isHispanic?: boolean
  ethnicityId: number
  relationshipTypeId: number
  email?: string
  mobile: string
  /** Optional since script 894. */
  bloodGroupId?: number
  maritalStatus?: number
  isHead: boolean
  hasPortalAccess: boolean
  loginEmail?: string
  password?: string
}

/**
 * The body of `Family/SaveFamily`: the family fields, the code when the parish types its ids, at least one member, and the household (script 885):
 * `createAsHousehold` makes the new family a household of its own, otherwise `householdId` names the active household it joins.
 */
export interface FamilyInput extends FamilyBaseInput {
  code?: string
  members: FamilyMemberInput[]
  createAsHousehold: boolean
  householdId?: number
}

/** The body of `Family/UpdateFamily`: the family fields plus the id (the code never changes; the head is changed in the Change Head Of Family dialog). */
export interface FamilyUpdateInput extends FamilyBaseInput {
  id: number
}

/** The body of `Family/BulkUpdateFamilies`: the families and only the fields to change (an empty field keeps the stored value). */
export interface FamilyBulkUpdateInput {
  familyIds: number[]
  homePhone?: string
  isActive?: boolean
  mailingCity?: string
  mailingStateId?: number
  mailingZipCode?: string
  mailingCountryId?: number
  copyPhysicalToMailing: boolean
}

/** The values of the add and edit family form: every text as text, the selects as id text (empty when none), the switches as booleans; the household fields are used on an add only. */
export interface FamilyFormValues {
  code: string
  name: string
  homePhone: string
  email: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  isMailingSameAsPhysical: boolean
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingCountryId: string
  mailingStateId: string
  mailingZipCode: string
  isActive: boolean
  createAsHousehold: boolean
  householdId: string
}

/** The values of the Add Member dialog of a new family: the selects as id text, gender `'0'` male / `'1'` female, Hispanic `''` not stated / `'1'` / `'0'`. */
export interface FamilyMemberFormValues {
  code: string
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  dateOfBirth: string
  gender: string
  isHispanic: string
  ethnicityId: string
  relationshipTypeId: string
  email: string
  mobile: string
  bloodGroupId: string
  maritalStatus: string
  isHead: boolean
  hasPortalAccess: boolean
  loginEmail: string
  password: string
}

/** One member added to a new family before the save: the dialog values under a stable key for the members table. */
export interface FamilyMemberDraft {
  key: number
  values: FamilyMemberFormValues
}

/** The values of the bulk edit form: the selected families and the fields to change (an empty field keeps the stored value). */
export interface FamilyBulkFormValues {
  familyIds: number[]
  homePhone: string
  isActive: string
  mailingCity: string
  mailingCountryId: string
  mailingStateId: string
  mailingZipCode: string
  copyPhysicalToMailing: boolean
}

/** One parish a family may move to (`FamilyTransfer/GetFamilyTransferDestinations`): a live main parish of any diocese other than this one (decision F7). */
export interface TransferDestination {
  id: number
  name: string
  dioceseName: string
  city: string | null
}

/**
 * One movement of a family (`FamilyTransferHistory/GetFamilyTransferHistory`), latest first: a transfer request of phase 16 step E (any status), or a direct
 * transfer made before it (a negative id, no code, status Completed).
 */
export interface FamilyTransferHistory {
  id: number
  code: string | null
  fromDioceseName: string
  fromParishName: string
  toDioceseName: string
  toParishName: string
  transferDate: string | null
  reason: string | null
  initiatedByName: string | null
  approvedByName: string | null
  acceptedByName: string | null
  status: number
  statusName: string
}

/**
 * One family formation a family was a previous family or the new family of (`FamilyFormationHistory/GetFamilyFormationHistory`, phase 16 step F), latest
 * first: the reference, the members' names in the order of the request ("; " between) and their count, the new family and its parish, the dates, the approvals
 * and the status.
 */
export interface FamilyFormationRecord {
  id: number
  code: string
  familyName: string
  newFamilyCode: string | null
  memberNames: string
  memberCount: number
  destinationParishName: string
  destinationDioceseName: string
  statusName: string
  requestedAt: string
  effectiveOn: string | null
  partnerDecidedByName: string | null
  destinationDecidedByName: string | null
}

/** The body of `FamilyTransfer/SaveFamilyTransfer`: a transfer request for the family (the source parish approves it, the destination accepts it). */
export interface FamilyTransferInput {
  familyId: number
  toParishId: number
  reason: string
  proposedOn?: string
  remarks?: string
}

/** The values of the Request Transfer dialog: the destination as id text and the proposed date as `yyyy-MM-dd`. */
export interface FamilyTransferFormValues {
  toParishId: string
  reason: string
  proposedOn: string
  remarks: string
}

/** One member who may become the Head of Family (`FamilyHead/GetFamilyHeadCandidates`): active, 18 or older, with a head-eligible relationship. */
export interface FamilyHeadCandidate {
  id: number
  code: string
  fullName: string
  relationshipName: string
  isHead: boolean
}

/** Where a head change came from: 1 the Change Head Of Family dialog, 2 another family or member save, an import or a registration. */
export type FamilyHeadChangeSource = 1 | 2

/** One change of the Head of Family (`FamilyHead/GetFamilyHeadHistory`), latest first. */
export interface FamilyHeadHistory {
  id: number
  previousMemberId: number | null
  previousHeadName: string | null
  newMemberId: number | null
  newHeadName: string | null
  /** The date the change took effect (ISO date). */
  effectiveOn: string
  reason: string | null
  source: FamilyHeadChangeSource
  changedByName: string | null
  /** When the change was saved (UTC ISO). */
  changedAt: string
}

/** Why the head of a family is not valid: 1 no head, 2 not a live member of the family, 3 archived or inactive, 4 relationship not head-eligible, 5 under 18. */
export type FamilyHeadIssueType = 1 | 2 | 3 | 4 | 5

/** One family of the Head Of Family Report (`FamilyHead/GetFamilyHeadIssues`). */
export interface FamilyHeadIssue {
  id: number
  code: string
  name: string
  isActive: boolean
  headMemberId: number | null
  headName: string | null
  issueType: FamilyHeadIssueType
  eligibleMemberCount: number
}

/** The query of the Head Of Family Report: the shared paging, search (prefix of the family id or name) and sort (`code`, `name`, `issue`), and the issue filter. */
export interface FamilyHeadIssueQuery extends PageQuery {
  issueType?: FamilyHeadIssueType
}

/** The body of `FamilyHead/ChangeFamilyHead`: the family, the new head, the effective date (ISO date) and the reason. */
export interface FamilyHeadChangeInput {
  familyId: number
  memberId: number
  effectiveOn: string
  reason: string
}

/** The values of the Change Head Of Family dialog: the select as id text, the date as ISO text. */
export interface FamilyHeadChangeFormValues {
  memberId: string
  effectiveOn: string
  reason: string
}
