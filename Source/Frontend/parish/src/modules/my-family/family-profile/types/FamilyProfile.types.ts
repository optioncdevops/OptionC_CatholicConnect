/** The family part of the Family Profile (`FamilyProfile/GetMyFamilyProfile`, `family`). */
export interface FamilyProfileFamily {
  id: number
  code: string
  name: string
  parishName: string
  dioceseName: string | null
  missionParishName: string | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  stateName: string | null
  zipCode: string
  countryId: number
  countryName: string | null
  /** True when the mailing address is the physical one (the mailing fields are then null). */
  isMailingSameAsPhysical: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingStateName: string | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  mailingCountryName: string | null
  homePhone: string
  email: string
  /** ISO date. */
  registeredOn: string
  isActive: boolean
  headMemberId: number | null
  headName: string | null
  ownMemberId: number
  isOwnHead: boolean
  /** The signed-in member is the Head of Family and the parish allows the head to update the family (General Settings, script 860). */
  canEditFamily: boolean
  /** The household the family belongs to (script 852, owner decision F20), or null when it belongs to none. */
  householdCode: string | null
  householdName: string | null
  /** The Head of Household, or null when the household has no valid head. */
  householdHeadName: string | null
}

/** One member of the Family Profile (`members`, the head first). `email`, `mobile` and `dateOfBirth` are filled for the signed-in member only (owner decision F16). */
export interface FamilyProfileMember {
  id: number
  fullName: string
  relationshipName: string
  isHead: boolean
  isSelf: boolean
  isActive: boolean
  /** A photo is stored for the member (`MemberProfile/GetMyMemberPhoto`); never required. */
  hasPhoto: boolean
  email: string | null
  mobile: string | null
  /** ISO date, the signed-in member only. */
  dateOfBirth: string | null
}

/** The Family Profile of the Member Portal: the signed-in member's own family. */
export interface FamilyProfile {
  family: FamilyProfileFamily
  members: FamilyProfileMember[]
}

/** Whether a member has received the four sacraments the status grid shows (`SacramentalRecord/GetMySacramentStatus`): a register entry or a date in the member's summary. */
export interface FamilySacramentStatus {
  id: number
  fullName: string
  relationshipName: string
  isSelf: boolean
  hasBaptism: boolean
  hasEucharist: boolean
  hasConfirmation: boolean
  hasMatrimony: boolean
}

/** A country of the Edit Family Info dialog; `hasStates` says a state is required. */
export interface FamilyProfileCountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the Edit Family Info dialog with its country. */
export interface FamilyProfileStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The countries and states of the Edit Family Info dialog (`Profile/GetProfileOptions`, open to every signed-in user). */
export interface FamilyProfileOptions {
  countries: FamilyProfileCountryOption[]
  states: FamilyProfileStateOption[]
}

/** The body of `FamilyProfile/UpdateMyFamily`: the family's home phone, e-mail, physical address and, unless it is the same, the mailing address. The API knows the family. */
export interface FamilyProfileUpdateInput {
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
}

/** The values of the Edit Family Info dialog: every text as text, the selects as id text (empty when none), the checkbox as a boolean. */
export interface FamilyProfileFormValues {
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
}

/** The household of the signed-in member's family (`MyHousehold/GetMyHousehold`, script 882); the API answers no data when the family is in none. */
export interface MyHouseholdSummary {
  id: number
  code: string | null
  name: string
  /** The Head of Household ("Last, First"), or null when the household has no valid head. */
  headName: string | null
  headFamilyName: string | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateName: string | null
  zipCode: string
  countryName: string | null
  isActive: boolean
  /** ISO date, or null. */
  inactiveOn: string | null
  /** ISO date the member's family joined the household. */
  joinedOn: string | null
  familyCount: number
  memberCount: number
  /** The signed-in member is the Head of Household (only then the My Household page is in the menu). */
  isHead: boolean
}
