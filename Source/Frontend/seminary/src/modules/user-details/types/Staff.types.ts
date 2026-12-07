import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the staff list (`Staff/GetStaffList`, `StaffQueryDTO`): paged, searched on name and e-mail, sorted on Name, StartDate or Status. */
export type StaffQuery = PageQuery

/** The roles and permission groups a staff member carries (shared by the list row and the detail). */
interface StaffRoles {
  id: number
  email: string
  isAdmin: boolean
  isFormator: boolean
  isFaculty: boolean
  /** The role numbers ("1,3") and names ("Admin, Faculty") the stored procedure defines: 1 Admin, 2 Formator, 3 Faculty. */
  roleIds: string
  roleNames: string
  hasAdministration: boolean
  hasFormationDecisions: boolean
  /** The seminary's Administrator: keeps Admin with both groups and every right. */
  isAdministrator: boolean
  startDate: string
  endDate: string | null
}

/** A row of the staff list (`StaffListResult`). */
export interface StaffRow extends StaffRoles {
  name: string
  /** Whether the sign-in account is active (the switch of the list). */
  accountIsActive: boolean
  /** 1 Active, 2 Ended, 3 Future. */
  status: number
}

/** Staff/SetStaffActive (StaffActiveDTO): the Active switch of the list. */
export interface StaffActiveInput {
  id: number
  isActive: boolean
}

/** One staff member to edit (`Staff/GetStaff`, `StaffResult`). */
export interface StaffDetail extends StaffRoles {
  firstName: string
  lastName: string
  mobile: string | null
  hasConfidentialDocuments: boolean
  isActive: boolean
  prefixId: number | null
  middleName: string | null
  /** 0 Male, 1 Female. */
  gender: number | null
  dateOfBirth: string | null
  contactEmail: string | null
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
  /** The sign-in account of the person: active and locked (shared with the person's other seminaries). */
  accountIsActive: boolean
  isLocked: boolean
  /** Whether the person has a photo (`Staff/GetStaffPhoto` returns it). */
  hasPhoto: boolean
}

/** The fields an add and an update share (`StaffBaseDTO`). Dates are ISO dates. */
export interface StaffBaseInput {
  /** The sign-in e-mail: on an add an existing account with it is reused; on an update it replaces the account's e-mail. */
  email: string
  firstName: string
  lastName: string
  mobile: string | null
  /** The role numbers (StaffRoleOption.id); the backend takes several, the form chooses one. */
  roleIds: number[]
  prefixId: number | null
  middleName: string | null
  gender: number | null
  dateOfBirth: string | null
  contactEmail: string | null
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
  isActive: boolean
  isLocked: boolean
  hasAdministration: boolean
  hasFormationDecisions: boolean
  hasConfidentialDocuments: boolean
  startDate: string
  endDate: string | null
}

/** `Staff/SaveStaff` (`StaffDTO`): the password is needed only when the e-mail has no account yet. */
export interface StaffAddInput extends StaffBaseInput {
  password: string | null
}

/** `Staff/UpdateStaff` (`StaffUpdateDTO`): the e-mail never changes. */
export interface StaffUpdateInput extends StaffBaseInput {
  id: number
}

/** An option of a staff list (`StaffOptionResult`): a prefix or a country. */
export interface StaffOption {
  id: number
  name: string
}

/** An active state with its country (`StaffStateOptionResult`). */
export interface StaffStateOption extends StaffOption {
  countryId: number
}

/** The lists of the Add / Edit Staff form (`Staff/GetStaffOptions`, `StaffOptionsResult`). */
export interface StaffOptions {
  roles: StaffRoleOption[]
  prefixes: StaffOption[]
  countries: StaffOption[]
  states: StaffStateOption[]
}

/** One role of the Role dropdown (Staff/GetStaffOptions, StaffRoleResult): the number that is stored and the name that is shown. */
export interface StaffRoleOption {
  id: number
  name: string
}

/** The Add / Edit Staff form. */
export interface StaffFormValues {
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  /** `'0'` Male, `'1'` Female, `''` none. */
  gender: string
  dateOfBirth: string
  phone: string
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
  email: string
  password: string
  confirmPassword: string
  /** The chosen role number as text (the select value). */
  roleId: string
  groups: string[]
  isActive: boolean
  startDate: string
  endDate: string
}