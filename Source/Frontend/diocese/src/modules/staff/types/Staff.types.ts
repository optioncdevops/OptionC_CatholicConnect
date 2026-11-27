/** The gender of a staff member (`Gender`: 0 Male, 1 Female). */
export type StaffGender = 0 | 1

/** The columns a directory row and the staff member of the form share: the account id, the name, the phone and the status. */
export interface StaffBase {
  id: number
  firstName: string
  lastName: string | null
  mobile: string | null
  isActive: boolean
}

/**
 * A row of the staff directory (`GetStaffMembers`): every diocese-portal account of the diocese, the administrator and the staff, with the role. `code` is null and `hasStaffRecord` false for an
 * account without a staff record (the administrator, a migrated diocese user): only a row with a staff record can be edited or deleted here.
 */
export interface StaffSummary extends StaffBase {
  code: string | null
  email: string | null
  roleName: string | null
  isAdministrator: boolean
  hasStaffRecord: boolean
}

/** The account and profile of one staff member (`GetStaff`, the `staff` part): the shared columns plus every field of the form. The password is never sent. */
export interface Staff extends StaffBase {
  code: string
  email: string
  gender: StaffGender | null
  primaryRoleId: number
  isLocked: boolean
  parishId: number | null
  prefixId: number | null
  middleName: string | null
  birthDate: string | null
  bloodGroupId: number | null
  contactEmail: string | null
  missionParishId: number | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  mailingSameAsAddress: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  notes: string | null
  hasPhoto: boolean
}

/** One staff member with the ids of every role (`GetStaff`). */
export interface StaffDetail {
  staff: Staff
  roleIds: number[]
}

/** A form list entry: an id and a name. */
export interface StaffLookup {
  id: number
  name: string
}

/** A parish option: the name and the city. */
export interface StaffParishOption extends StaffLookup {
  city: string
}

/** A mission parish option, with the parish it belongs to. */
export interface StaffMissionParishOption extends StaffParishOption {
  parishId: number
}

/** A state option, with its country. */
export interface StaffStateOption extends StaffLookup {
  countryId: number
}

/** How the diocese gives staff codes: generated (with a prefix) or typed on the form. */
export interface StaffCodeSetting {
  isAutoCode: boolean
  prefix: string | null
}

/** The lists of the staff form (`GetStaffOptions`). */
export interface StaffOptions {
  roles: StaffLookup[]
  prefixes: StaffLookup[]
  bloodGroups: StaffLookup[]
  parishes: StaffParishOption[]
  missionParishes: StaffMissionParishOption[]
  countries: StaffLookup[]
  states: StaffStateOption[]
  codeSetting: StaffCodeSetting
}

/** The list query: the paging contract of the API (rule F-14). */
export interface StaffQuery {
  pageNumber: number
  pageSize: number
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** Every field of the add and edit form (text, booleans and the list of role ids as text). */
export interface StaffFormValues {
  code: string
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  gender: string
  birthDate: string
  bloodGroupId: string
  parishId: string
  missionParishId: string
  roleIds: string[]
  primaryRoleId: string
  mobile: string
  contactEmail: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  mailingSameAsAddress: boolean
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingCountryId: string
  mailingStateId: string
  mailingZipCode: string
  loginEmail: string
  password: string
  confirmPassword: string
  isLocked: boolean
  isActive: boolean
  notes: string
}

/** The body of an add (`code` included) or update call; the password only when typed. */
export interface StaffInput {
  code?: string | null
  firstName: string
  lastName: string
  gender: StaffGender | null
  prefixId: number | null
  middleName: string | null
  birthDate: string | null
  bloodGroupId: number | null
  parishId: number | null
  missionParishId: number | null
  contactEmail: string | null
  mobile: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  zipCode: string
  countryId: number | null
  mailingSameAsAddress: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  notes: string | null
  loginEmail: string
  password: string | null
  confirmPassword: string | null
  isLocked: boolean
  isActive: boolean
  primaryRoleId: number
  roleIds: number[]
}

/** A row of the import workbook as the API read it (`StaffImport/ValidateStaffImport`): the worksheet row, the typed id (null when none) and the full name identify it in the preview. */
export interface StaffImportRow {
  rowNumber: number
  code: string | null
  name: string
  isValid: boolean
}

/** One problem of the import workbook: the worksheet row (0 is a closing note), the column and the API's message, shown unchanged. */
export interface StaffImportError {
  rowNumber: number
  column: string
  message: string
}

/** The answer of `ValidateStaffImport` (and the data of a refused `CommitStaffImport`, 422): the counts, every row and the errors. */
export interface StaffImportResult {
  totalRows: number
  validRows: number
  errorRows: number
  rows: StaffImportRow[]
  errors: StaffImportError[]
}

/** The answer of `CommitStaffImport`: how many staff members were saved. */
export interface StaffImportCommitResult {
  importedRows: number
}

/** The default password every imported account gets, typed twice on the Save step of the import (it is never part of the file and never returned). */
export interface StaffImportPasswordValues {
  defaultPassword: string
  confirmPassword: string
}
