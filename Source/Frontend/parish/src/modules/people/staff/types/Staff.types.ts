import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the staff grid (`Staff/GetStaffList`). */
export interface StaffRow {
  id: number
  code: string
  firstName: string
  lastName: string | null
  mobile: string | null
  email: string | null
  loginEmail: string
  primaryRoleName: string
  createdAt: string
  isActive: boolean
  isLocked: boolean
}

/** One staff member for the edit form (`Staff/GetStaff`, `staff`): every column with the names of the lookups; never the password or a file path. */
export interface Staff {
  id: number
  code: string
  prefixId: number | null
  prefixName: string | null
  firstName: string
  middleName: string | null
  lastName: string | null
  gender: number | null
  dateOfBirth: string
  bloodGroupId: number
  bloodGroupName: string
  missionParishId: number | null
  missionParishName: string | null
  primaryRoleId: number
  primaryRoleName: string
  mobile: string | null
  email: string | null
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingStateName: string | null
  mailingCountryId: number | null
  mailingCountryName: string | null
  mailingZipCode: string | null
  isPhysicalSameAsMailing: boolean
  physicalAddressLine1: string | null
  physicalAddressLine2: string | null
  physicalCity: string | null
  physicalStateId: number | null
  physicalStateName: string | null
  physicalCountryId: number | null
  physicalCountryName: string | null
  physicalZipCode: string | null
  loginEmail: string
  isActive: boolean
  isLocked: boolean
  hasPhoto: boolean
  createdAt: string
}

/** The answer of `Staff/GetStaff`: the staff member and every role id held (the primary role included). */
export interface StaffDetail {
  staff: Staff
  roleIds: number[]
}

/** A lookup row of the selects (role, prefix, mission parish). */
export interface StaffLookupOption {
  id: number
  name: string
}

/** A blood group of the form: the code shown in the select and the name. */
export interface StaffBloodGroupOption {
  id: number
  code: string
  name: string
}

/** A country of the address selects: `hasStates` decides whether the State select is shown and required. */
export interface StaffCountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the address selects with its country. */
export interface StaffStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The code setting of the staff form: with automatic codes the Id field is hidden on an add. */
export interface StaffSetting {
  isAutoCode: boolean
  staffCodePrefix: string | null
}

/** The answer of `Staff/GetStaffOptions`: the lists of the staff form in one call; the roles are the ones the signed-in user may give. */
export interface StaffOptions {
  roles: StaffLookupOption[]
  prefixes: StaffLookupOption[]
  bloodGroups: StaffBloodGroupOption[]
  missionParishes: StaffLookupOption[]
  countries: StaffCountryOption[]
  states: StaffStateOption[]
  setting: StaffSetting
}

/** The query of the grids: the shared paging, search (prefix of the last name, first name, code or sign-in e-mail) and sort (`code`, `name`, `role`, `createdOn`, `status`; `archivedOn` for the archived list). */
export type StaffQuery = PageQuery

/** The staff fields an add and an update both send, as the fields of the multipart form (`Staff/SaveStaff`, `Staff/UpdateStaff`). */
export interface StaffBaseInput {
  prefixId?: number
  firstName: string
  middleName?: string
  lastName: string
  gender: number
  dateOfBirth: string
  bloodGroupId: number
  missionParishId?: number
  primaryRoleId: number
  roleIds: number[]
  email?: string
  mobile: string
  mailingAddressLine1: string
  mailingAddressLine2?: string
  mailingCity: string
  mailingStateId?: number
  mailingCountryId: number
  mailingZipCode: string
  isPhysicalSameAsMailing: boolean
  physicalAddressLine1?: string
  physicalAddressLine2?: string
  physicalCity?: string
  physicalStateId?: number
  physicalCountryId?: number
  physicalZipCode?: string
  loginEmail: string
  password?: string
  confirmPassword?: string
  isActive: boolean
  isLocked: boolean
  photo?: File
}

/** The body of `Staff/SaveStaff` (multipart): the staff fields and the code when the parish types its ids. */
export interface StaffInput extends StaffBaseInput {
  code?: string
}

/** The body of `Staff/UpdateStaff` (multipart): the staff fields plus the id and the photo removal switch (the code never changes). */
export interface StaffUpdateInput extends StaffBaseInput {
  id: number
  removePhoto: boolean
}

/** The values of the add and edit staff form: every text as text, the selects as id text (empty when none), the roles as id texts, the photo as the file list of the upload control. */
export interface StaffFormValues {
  code: string
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  gender: string
  dateOfBirth: string
  bloodGroupId: string
  missionParishId: string
  primaryRoleId: string
  roleIds: string[]
  email: string
  mobile: string
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingStateId: string
  mailingCountryId: string
  mailingZipCode: string
  isPhysicalSameAsMailing: boolean
  physicalAddressLine1: string
  physicalAddressLine2: string
  physicalCity: string
  physicalStateId: string
  physicalCountryId: string
  physicalZipCode: string
  loginEmail: string
  password: string
  confirmPassword: string
  isActive: boolean
  isLocked: boolean
  photo: File[]
  removePhoto: boolean
}

/** One note of a staff member (`StaffNote/GetNotes`, latest first). */
export interface StaffNote {
  id: number
  staffId: number
  noteDate: string
  title: string | null
  notes: string
  createdAt: string
}

/** The body of `StaffNote/SaveNote`: the staff member, the date, the optional title and the text. */
export interface StaffNoteInput {
  staffId: number
  noteDate: string
  title?: string
  notes: string
}

/** The body of `StaffNote/UpdateNote`: the same fields plus the id (the staff member never changes). */
export interface StaffNoteUpdateInput extends StaffNoteInput {
  id: number
}

/** The values of the note dialog: the date as `yyyy-MM-dd`. */
export interface StaffNoteFormValues {
  noteDate: string
  title: string
  notes: string
}
