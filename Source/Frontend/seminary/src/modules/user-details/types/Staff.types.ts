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
  /** 1 Active, 2 Ended, 3 Future. */
  status: number
}

/** One staff member to edit (`Staff/GetStaff`, `StaffResult`). */
export interface StaffDetail extends StaffRoles {
  firstName: string
  lastName: string
  mobile: string | null
  hasConfidentialDocuments: boolean
  isActive: boolean
}

/** The fields an add and an update share (`StaffBaseDTO`). Dates are ISO dates. */
export interface StaffBaseInput {
  firstName: string
  lastName: string
  mobile: string | null
  isAdmin: boolean
  isFormator: boolean
  isFaculty: boolean
  hasAdministration: boolean
  hasFormationDecisions: boolean
  hasConfidentialDocuments: boolean
  startDate: string
  endDate: string | null
}

/** `Staff/SaveStaff` (`StaffDTO`): the password is needed only when the e-mail has no account yet. */
export interface StaffAddInput extends StaffBaseInput {
  email: string
  password: string | null
}

/** `Staff/UpdateStaff` (`StaffUpdateDTO`): the e-mail never changes. */
export interface StaffUpdateInput extends StaffBaseInput {
  id: number
}

/** The Add / Edit Staff form. */
export interface StaffFormValues {
  firstName: string
  lastName: string
  email: string
  password: string
  phone: string
  roles: string[]
  groups: string[]
  confidential: boolean
  startDate: string
  endDate: string
}
