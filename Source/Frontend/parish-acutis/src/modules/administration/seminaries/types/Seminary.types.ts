import type { PageQuery } from '@app/api/unwrapEnvelope'

/** Who owns a seminary as the API stores it: 1 Diocese, 2 Congregation. */
export type SeminaryOwnerTypeValue = 1 | 2

/** A row of the seminary master list (`Seminary/GetSeminaries`). */
export interface SeminarySummary {
  id: number
  name: string
  abbreviation: string | null
  seminaryType: number
  ownerType: SeminaryOwnerTypeValue
  ownerName: string
  city: string
  locatedInDioceseName: string | null
  seminarianCount: number
  adminName: string | null
  isActive: boolean
}

/** The query of the master list: paging, search, sort and the owner type and status filters. */
export interface SeminaryListQuery extends PageQuery {
  ownerType?: number
  isActive?: boolean
}

/** One change of owner of a seminary (the history shown on the edit form). */
export interface SeminaryTransfer {
  id: number
  effectiveDate: string
  fromOwnerType: SeminaryOwnerTypeValue
  fromOwnerName: string
  toOwnerType: SeminaryOwnerTypeValue
  toOwnerName: string
  reason: string
  createdAt: string
}

/** One seminary with every field of the form, its owner, its Administrator (read only) and its ownership history (`Seminary/GetSeminary`). */
export interface Seminary {
  id: number
  name: string
  abbreviation: string | null
  seminaryType: number
  ownerType: SeminaryOwnerTypeValue
  ownerDioceseId: number | null
  ownerCongregationId: number | null
  ownerProvinceId: number | null
  ownerName: string
  ownerProvinceName: string | null
  locatedInDioceseId: number
  locatedInDioceseName: string | null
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
  adminFirstName: string | null
  adminLastName: string | null
  adminEmail: string | null
  adminMobile: string | null
  seminarianCount: number
  stageIds: number[]
  transfers: SeminaryTransfer[]
}

/** One choice of a select of the form (a diocese, a congregation or a country). */
export interface SeminaryOption {
  id: number
  name: string
}

/** A province of a congregation (the Province select is filtered by the chosen congregation). */
export interface SeminaryProvinceOption extends SeminaryOption {
  congregationId: number
}

/** One country, with its ISO two-letter code (the Country select shows "Name (Code)"). */
export interface SeminaryCountryOption extends SeminaryOption {
  code: string | null
}

/** A state of a country (the State select is filtered by the chosen country). */
export interface SeminaryStateOption extends SeminaryOption {
  countryId: number
}

/** The lists of the form and of the transfer dialog (`Seminary/GetSeminaryOptions`). */
export interface SeminaryOptions {
  dioceses: SeminaryOption[]
  congregations: SeminaryOption[]
  provinces: SeminaryProvinceOption[]
  states: SeminaryStateOption[]
  countries: SeminaryCountryOption[]
}

/** The owner of a seminary as an add or a transfer sends it: the diocese, or the congregation with an optional province. */
export interface SeminaryOwnerInput {
  ownerType: number
  ownerDioceseId: number | null
  ownerCongregationId: number | null
  ownerProvinceId: number | null
}

/** The seminary fields an add or an update sends (`UpdateSeminary` adds the id; the owner and the Administrator are never updated here). */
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

/** What Add Seminary sends (`SaveSeminary`): the owner, the seminary and its first Administrator. */
export interface SeminaryCreateInput extends SeminaryOwnerInput, SeminaryInput {
  adminFirstName: string
  adminLastName: string
  adminEmail: string
  adminMobile: string | null
  adminPassword: string
}

/** What Transfer Ownership sends (`TransferSeminaryOwnership`). */
export interface SeminaryTransferInput extends SeminaryOwnerInput {
  id: number
  reason: string
  effectiveDate: string
}

/** The owner fields of a form (selects hold the id as text). */
export interface SeminaryOwnerFormValues {
  ownerType: string
  ownerDioceseId: string
  ownerCongregationId: string
  ownerProvinceId: string
}

/** The values of the seminary form: every field is text (selects hold the id as text, the stages a list of ids as text). */
export interface SeminaryFormValues extends SeminaryOwnerFormValues {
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

/** The values of the Transfer Ownership dialog. */
export interface SeminaryTransferFormValues extends SeminaryOwnerFormValues {
  reason: string
  effectiveDate: string
}
