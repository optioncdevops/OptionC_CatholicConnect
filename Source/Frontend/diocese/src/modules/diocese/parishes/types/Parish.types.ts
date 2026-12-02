import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One entry of a form list (a vicariate, a priest, a country), as the Diocese API sends it (`LookupResult`). */
export interface ParishLookup {
  id: number
  name: string
}

/** A state with the country it belongs to (`StateLookupResult`). */
export interface ParishStateOption extends ParishLookup {
  countryId: number
}

/** A parish as the list shows it (`ParishBaseResult`). */
export interface ParishSummary {
  id: number
  code: string
  name: string
  patron: string
  vicariateId: number | null
  vicariateName: string | null
  establishedOn: string
  pastorId: number | null
  pastorName: string | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number
  stateName: string
  zipCode: string
  mobile: string
}

/** A parish with every field of the edit form (`ParishResult`). */
export interface Parish extends ParishSummary {
  startedOn: string
  countryId: number
  countryName: string
  landline: string | null
  email: string
  website: string | null
  landmark: string | null
  history: string | null
  notes: string | null
}

/** A mission parish of a parish, as the parish edit and profile pages list them (`MissionParishLinkResult`). */
export interface MissionParishLink {
  id: number
  code: string
  name: string
  patron: string
  city: string
}

/** The gender of the parish administrator (`Gender`: 0 Male, 1 Female). */
export type Gender = 0 | 1

/** The login of the parish administrator (`ParishAdministratorResult`); the password is never sent by the API. */
export interface ParishAdministrator {
  firstName: string
  lastName: string | null
  gender: Gender | null
  email: string
}

/** A pastor who is not the parish priest (role 6), an associate (role 11) or an assistant (role 12) pastor of the parish (`ParishClergyResult`). */
export interface ParishClergyMember {
  userId: number
  name: string
  roleId: number
}

/** One parish with its mission parishes, administrator and clergy (`ParishDetailResult`, one call). */
export interface ParishDetail {
  parish: Parish
  missionParishes: MissionParishLink[]
  administrator: ParishAdministrator | null
  clergy: ParishClergyMember[]
}

/** The lists of the parish form (`ParishOptionsResult`) and whether the server generates the Id. */
export interface ParishOptions {
  isAutoCode: boolean
  prefix: string | null
  vicariates: ParishLookup[]
  /** Pastors without a parish: the choices for the parish priest and the pastors of a new parish. */
  freePastors: ParishLookup[]
  /** Every active priest: the choices for associate and assistant pastors. */
  clergy: ParishLookup[]
  countries: ParishLookup[]
  states: ParishStateOption[]
}

/**
 * What the parish form sends (`ParishDTO` on an add, `ParishUpdateDTO` on an update). The code, the clergy and the administrator account
 * (with its password typed twice) only on an add: an update never sends the account, so the API keeps it as it is.
 */
export interface ParishInput {
  name: string
  patron: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number
  zipCode: string
  countryId: number
  mobile: string
  landline: string | null
  email: string
  website: string | null
  history: string | null
  notes: string | null
  vicariateId: number | null
  landmark: string | null
  adminFirstName?: string
  adminLastName?: string
  adminGender?: Gender
  adminEmail?: string
  adminPassword?: string
  adminConfirmPassword?: string
  code?: string | null
  pastorId?: number | null
  pastorIds?: number[]
  associatePastorIds?: number[]
  assistantPastorIds?: number[]
}

/** The list query of the parish list (`ParishQueryDTO`): the shared paging plus an optional vicariate. */
export interface ParishQuery extends PageQuery {
  vicariateId?: number
}

/** The values of the parish form: every field is text (ids as text for the selects, id lists as text arrays), dates are `yyyy-MM-dd`. */
export interface ParishFormValues {
  code: string
  name: string
  patron: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  mobile: string
  landline: string
  email: string
  website: string
  history: string
  notes: string
  vicariateId: string
  landmark: string
  pastorId: string
  pastorIds: string[]
  associatePastorIds: string[]
  assistantPastorIds: string[]
  adminFirstName: string
  adminLastName: string
  adminGender: string
  adminEmail: string
  adminPassword: string
  adminConfirmPassword: string
}

/** A row of the import workbook as the API read it (`ParishImport/ValidateParishImport`): the worksheet row, the typed id (null when none) and the name identify it in the preview; the administrator password is never returned. */
export interface ParishImportRow {
  rowNumber: number
  code: string | null
  name: string
  isValid: boolean
}

/** One problem of the import workbook: the worksheet row (0 is a closing note), the column and the API's message, shown unchanged. */
export interface ParishImportError {
  rowNumber: number
  column: string
  message: string
}

/** The answer of `ValidateParishImport` (and the data of a refused `CommitParishImport`, 422): the counts, every row and the errors. */
export interface ParishImportResult {
  totalRows: number
  validRows: number
  errorRows: number
  rows: ParishImportRow[]
  errors: ParishImportError[]
}

/** The answer of `CommitParishImport`: how many parishes were saved. */
export interface ParishImportCommitResult {
  importedRows: number
}
