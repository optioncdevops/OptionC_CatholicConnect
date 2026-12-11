import type { PageQuery } from '@app/api/unwrapEnvelope'

/** Where a staff person comes from (`StaffSource` of the API): 1 entered, 2 assigned by a congregation (read only), 3 parish member, 4 pastor, 5 religious. */
export type StaffSource = 1 | 2 | 3 | 4 | 5

/** One row of the Staff list (`Staff/GetStaffList`). */
export interface StaffRow {
  id: number
  name: string
  firstName: string
  lastName: string
  email: string | null
  jobRoleId: number
  jobRoleName: string
  categoryName: string
  source: StaffSource
  sourceName: string
  dateFrom: string
  dateTo: string | null
  isPortalAdmin: boolean
  canSignIn: boolean
  isReadOnly: boolean
  hasEmail: boolean
}

/** One staff row for the form and the details page (`Staff/GetStaff`, `staff`). */
export interface StaffRecord {
  id: number
  personSource: StaffSource
  personId: number | null
  firstName: string
  lastName: string
  email: string | null
  phone: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  jobRoleId: number
  jobRoleName: string
  source: StaffSource
  dateFrom: string
  dateTo: string | null
  notes: string | null
  isPortalAdmin: boolean
  canSignIn: boolean
  isReadOnly: boolean
}

/** One row of the person's role history in the institution. */
export interface StaffHistoryRow {
  id: number
  jobRoleId: number
  jobRoleName: string
  dateFrom: string
  dateTo: string | null
}

/** The answer of `Staff/GetStaff`. */
export interface StaffDetail {
  staff: StaffRecord
  history: StaffHistoryRow[]
}

/** One person of the picker (`Staff/GetStaffPeople`): the name, the parish and the kind only (the API answers no contact data). */
export interface StaffPerson {
  id: number
  name: string
  parishName: string | null
  kind: string
}

/** An active job role of the institution (`JobRole/GetJobRoleOptions`). */
export interface StaffJobRoleOption {
  id: number
  name: string
  categoryName: string
}

/** The query of the Staff list (`StaffQueryDTO`). */
export interface StaffQuery extends PageQuery {
  status?: number
  jobRoleId?: number
  source?: number
}

/** The query of the person picker (`StaffPersonQueryDTO`). */
export interface StaffPersonQuery extends PageQuery {
  personSource: number
}

/** The values of the staff form. */
export interface StaffFormValues {
  personSource: string
  personId: string
  firstName: string
  lastName: string
  email: string
  phone: string
  addressLine1: string
  addressLine2: string
  city: string
  zipCode: string
  jobRoleId: string
  dateFrom: string
  notes: string
}

/** The shared fields of a save (`StaffBaseDTO`). */
export interface StaffFieldsInput {
  jobRoleId: number
  dateFrom: string
  notes: string | null
  firstName: string | null
  lastName: string | null
  email: string | null
  phone: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
}

/** The body of `Staff/SaveStaff`. */
export interface StaffInput extends StaffFieldsInput {
  personSource: number
  personId: number | null
}

/** The body of `Staff/UpdateStaff`. */
export interface StaffUpdateInput extends StaffFieldsInput {
  id: number
}

/** The values of the End dialog. */
export interface StaffEndFormValues {
  dateTo: string
}

/** The access of one grantable module (`StaffAccess/GetStaffAccess`): 0 None, 1 View, 2 Manage. */
export interface StaffAccessFeature {
  featureId: number
  title: string
  sortOrder: number
  accessLevel: number
}

/** The Access tab of a staff person. */
export interface StaffAccess {
  portalRole: number
  features: StaffAccessFeature[]
}

/** The body of `StaffAccess/SaveStaffAccess`. */
export interface StaffAccessInput {
  staffId: number
  features: { featureId: number; accessLevel: number }[]
}

/** One row of the import check. */
export interface StaffImportRow {
  rowNumber: number
  name: string
  roleName: string
  canSignIn: boolean
  isValid: boolean
}

/** One message of the import check. */
export interface StaffImportMessage {
  rowNumber: number
  column: string
  message: string
}

/** The check of an import file (`StaffImport/ValidateStaffImport`, or the body of a refused confirm). */
export interface StaffImportResult {
  totalRows: number
  validRows: number
  errorRows: number
  rows: StaffImportRow[]
  messages: StaffImportMessage[]
}

/** The answer of `StaffImport/CommitStaffImport`. */
export interface StaffImportCommitResult {
  importedRows: number
  skippedRows: number
  invitedRows: number
}

/** The record identity of `/edit-staff` and `/staff-details` (rule F-22). */
export interface StaffRecordState {
  id: number
}
