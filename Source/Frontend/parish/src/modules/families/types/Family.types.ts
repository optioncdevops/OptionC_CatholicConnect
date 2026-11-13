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
  missionParishName: string | null
}

/** One family for the edit form (`Family/GetFamily`, `family`): every column with the names of the head, the mission parish, the states and the countries. */
export interface Family {
  id: number
  code: string
  name: string
  homePhone: string
  email: string
  headMemberId: number | null
  headName: string
  missionParishId: number | null
  missionParishName: string | null
  baseCommunityId: number | null
  baseCommunityName: string | null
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

/** A lookup row of the selects (mission parish, prefix, ethnicity, relationship). */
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
  missionParishes: LookupOption[]
  countries: CountryOption[]
  states: StateOption[]
  setting: FamilySetting
  prefixes: LookupOption[]
  ethnicities: LookupOption[]
  bloodGroups: BloodGroupOption[]
  relationshipTypes: LookupOption[]
  /** The active base communities of the parish (an inactive one the family already has comes from the family row). */
  baseCommunities: LookupOption[]
}

/** The query of the grid: the shared paging, search (prefix of the code or name) and sort (`code`, `name`, `headName`, `registeredOn`, `status`). */
export type FamilyQuery = PageQuery

/** The family fields an add and an update both send (`Family/SaveFamily`, `Family/UpdateFamily`). */
export interface FamilyBaseInput {
  name: string
  homePhone: string
  email: string
  missionParishId?: number
  baseCommunityId?: number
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
  bloodGroupId: number
  maritalStatus?: number
  isHead: boolean
  hasPortalAccess: boolean
  loginEmail?: string
  password?: string
}

/** The body of `Family/SaveFamily`: the family fields, the code when the parish types its ids, and at least one member. */
export interface FamilyInput extends FamilyBaseInput {
  code?: string
  members: FamilyMemberInput[]
}

/** The body of `Family/UpdateFamily`: the family fields plus the id and the head (the code never changes). */
export interface FamilyUpdateInput extends FamilyBaseInput {
  id: number
  headMemberId?: number
}

/** The body of `Family/BulkUpdateFamilies`: the families and only the fields to change (an empty field keeps the stored value). */
export interface FamilyBulkUpdateInput {
  familyIds: number[]
  homePhone?: string
  missionParishId?: number
  isActive?: boolean
  mailingCity?: string
  mailingStateId?: number
  mailingZipCode?: string
  mailingCountryId?: number
  copyPhysicalToMailing: boolean
}

/** The values of the add and edit family form: every text as text, the selects as id text (empty when none), the switches as booleans. */
export interface FamilyFormValues {
  code: string
  name: string
  homePhone: string
  email: string
  missionParishId: string
  baseCommunityId: string
  headMemberId: string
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
  missionParishId: string
  isActive: string
  mailingCity: string
  mailingCountryId: string
  mailingStateId: string
  mailingZipCode: string
  copyPhysicalToMailing: boolean
}

/** One target of the Transfer Family dialog (`FamilyTransfer/GetTransferOptions`): a main parish (`mainParishId` null) or a mission parish of one. */
export interface TransferTarget {
  id: number
  name: string
  mainParishId: number | null
}

/** One transfer of a family (`FamilyTransfer/GetFamilyHistory`), latest first. */
export interface FamilyTransferHistory {
  id: number
  familyName: string
  fromParishName: string
  fromMissionParishName: string | null
  toParishName: string
  toMissionParishName: string | null
  transferredAt: string
  pastorFeedback: string
}

/** The body of `FamilyTransfer/TransferFamily`: the family, the target parish, one of its mission parishes and the pastor's feedback. */
export interface FamilyTransferInput {
  familyId: number
  toParishId: number
  toMissionParishId?: number
  pastorFeedback: string
}

/** The values of the Transfer Family dialog: the selects as id text. */
export interface FamilyTransferFormValues {
  toParishId: string
  toMissionParishId: string
  pastorFeedback: string
}
