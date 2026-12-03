/** One row of the Seminaries list (`OwnerSeminaryListResult`): `isOwned` is false for a seminary owned by another that only stands in the diocese (read only). */
export interface SeminaryListRow {
  id: number
  name: string
  abbreviation: string | null
  seminaryType: number
  city: string
  locatedInDioceseName: string | null
  ownerName: string
  seminarianCount: number
  adminName: string
  isActive: boolean
  isOwned: boolean
}

/** One seminary as the edit form receives it (`OwnerSeminaryResult`); the Administrator is shown read only. */
export interface SeminaryDetail {
  id: number
  name: string
  abbreviation: string | null
  seminaryType: number
  ownerName: string
  locatedInDioceseId: number
  establishedOn: string | null
  /** When the record was created (Seminary.Seminary.CreatedAt, UTC), shown as Created On. */
  createdOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string
  county: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number
  phone: string | null
  fax: string | null
  email: string
  website: string | null
  isActive: boolean
  isOwned: boolean
  adminFirstName: string | null
  adminLastName: string | null
  adminEmail: string | null
  adminMobile: string | null
  stageIds: number[]
}

/** One choice of a select of the form (a diocese or a country). */
export interface SeminaryOption {
  id: number
  name: string
}

/** One country, with its ISO two-letter code (the Country select shows "Name (Code)"). */
export interface SeminaryCountryOption extends SeminaryOption {
  code: string | null
}

/** One state, with its country (the State select is filtered by the chosen country). */
export interface SeminaryStateOption extends SeminaryOption {
  countryId: number
}

/** The lists of the form (`OwnerSeminaryOptionsResult`). */
export interface SeminaryOptions {
  dioceses: SeminaryOption[]
  states: SeminaryStateOption[]
  countries: SeminaryCountryOption[]
}

/** The seminary fields an add or an update sends (`OwnerSeminaryBaseDTO`); the owner is never sent: it comes from the signed-in account. */
export interface SeminaryInput {
  name: string
  abbreviation: string | null
  seminaryType: number
  stageIds: number[]
  locatedInDioceseId: number
  establishedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string
  county: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number
  phone: string | null
  fax: string | null
  email: string
  website: string | null
}

/** What Add Seminary sends (`OwnerSeminaryDTO`): the seminary and its first Administrator. */
export interface SeminaryCreateInput extends SeminaryInput {
  adminFirstName: string
  adminLastName: string
  adminEmail: string
  adminMobile: string | null
  adminPassword: string
}

/** The values of the seminary form: every field is text (selects hold the id as text, the stages a list of ids as text). */
export interface SeminaryFormValues {
  name: string
  seminaryType: string
  stageIds: string[]
  locatedInDioceseId: string
  addressLine1: string
  addressLine2: string
  city: string
  county: string
  stateId: string
  zipCode: string
  countryId: string
  phone: string
  fax: string
  email: string
  website: string
  adminFirstName: string
  adminLastName: string
  adminEmail: string
  adminMobile: string
  adminPassword: string
  confirmPassword: string
}
