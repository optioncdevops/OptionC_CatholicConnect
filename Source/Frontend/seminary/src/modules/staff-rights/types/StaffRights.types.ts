export type { DirectoryPerson, MenuKey, PermissionGroup, StaffInput, StaffRole, StaffRow, StaffStatus, UserRightInput, UserRightRow } from '@prototype'

/** The Add / Edit Staff form. */
export interface StaffFormValues {
  directoryId: string
  title: string
  firstName: string
  lastName: string
  email: string
  phone: string
  roles: string[]
  groups: string[]
  confidential: boolean
  startDate: string
  endDate: string
}

/** The filters of the staff list. */
export interface StaffFilters {
  role: string | null
  status: string | null
}
