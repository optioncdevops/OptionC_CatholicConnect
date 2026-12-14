/** A lookup of the forms (`id`, `name`). */
export interface RegistrationLookup {
  id: number
  name: string
}

/** A blood group of the forms (the code is shown). */
export interface RegistrationBloodGroup {
  id: number
  code: string
  name: string
}

/** A program of the parish with its study level (the Program select follows the chosen study level). */
export interface RegistrationProgram {
  id: number
  name: string
  studyLevelId: number | null
}

/** A country with whether it has states. */
export interface RegistrationCountry {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state with its country. */
export interface RegistrationState {
  stateId: number
  countryId: number
  stateName: string
}

/** The parish card of the public page: name, address and pastor name only, whether registration is open, and the default country and state. */
export interface RegistrationParish {
  parishName: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateName: string | null
  zipCode: string
  countryName: string | null
  pastorName: string | null
  isOpen: boolean
  parishCountryId: number
  parishStateId: number | null
}

/** The answer of `PublicRegistration/GetRegistrationForm`: the card and the lists of the forms. */
export interface RegistrationForm {
  parish: RegistrationParish
  countries: RegistrationCountry[]
  states: RegistrationState[]
  prefixes: RegistrationLookup[]
  ethnicities: RegistrationLookup[]
  bloodGroups: RegistrationBloodGroup[]
  relationshipTypes: RegistrationLookup[]
  /** The parish's Data Acquisition lists of the member registration (P62). */
  studyLevels: RegistrationLookup[]
  programs: RegistrationProgram[]
  occupations: RegistrationLookup[]
}

/** One person of a registration as the API takes it (the profile of the Add Member dialog). */
export interface RegistrationPersonInput {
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
}

/** The body of `PublicRegistration/RegisterFamily`: the key, the family contact columns and its people. */
export interface FamilyRegistrationInput {
  key: string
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
  members: RegistrationPersonInput[]
}

/** The body of `PublicRegistration/RegisterMember`: the key, the person, the member's own address and the profile fields of the legacy form (P62). */
export interface MemberRegistrationInput extends RegistrationPersonInput {
  key: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
  studyLevelId?: number
  programId?: number
  occupationId?: number
  annualIncome?: number
}

/** The values of a person (the selects as id text; gender `'0'` / `'1'`; Hispanic `''` not stated, `'1'`, `'0'`). */
export interface PersonFormValues {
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
  /** The member registration only (P62): the member's own address and profile; empty and unused for a person of a family registration. */
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  studyLevelId: string
  programId: string
  occupationId: string
  annualIncome?: number
}

/** One person added to a family registration before it is sent, under a stable key for the table. */
export interface PersonDraft {
  key: number
  values: PersonFormValues
}

/** The values of the family form. */
export interface FamilyRegistrationFormValues {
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
}

/** The two registrations of the online registration, each on its own page. */
export type RegistrationKind = 'family' | 'member'
