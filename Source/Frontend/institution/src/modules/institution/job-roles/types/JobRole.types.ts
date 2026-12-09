import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * An active job role of the institution (`JobRole/GetJobRoleOptions`, IN32): the staff form's Job Role select reads these. `systemCode` is the fixed code of a seeded role
 * (it survives a rename), `null` for a role the institution added.
 */
export interface JobRoleOption {
  id: number
  name: string
  roleCategoryId: number
  categoryName: string
  systemCode: string | null
}

/** A job role of the Job Roles list and the edit dialog (`JobRole/GetJobRoles`, `JobRole/GetJobRoleById`). */
export interface JobRoleRow extends JobRoleOption {
  displayOrder: number
  isActive: boolean
  /** The current staff rows that hold the role: a role held is never deleted, only deactivated. */
  currentStaffCount: number
}

/** A job role category (`JobRole/GetJobRoleCategories`). */
export interface JobRoleCategory {
  id: number
  name: string
}

/** The query of the Job Roles list (`JobRoleQueryDTO`): paging, search, sort and the status filter. */
export interface JobRoleQuery extends PageQuery {
  isActive?: boolean
}

/** The values of the job role dialog. */
export interface JobRoleFormValues {
  name: string
  roleCategoryId: string
  displayOrder: string
  isActive: boolean
}

/** The body of `JobRole/SaveJobRole`. */
export interface JobRoleInput {
  name: string
  roleCategoryId: number
  displayOrder: number
  isActive: boolean
}

/** The body of `JobRole/UpdateJobRole`. */
export interface JobRoleUpdateInput extends JobRoleInput {
  id: number
}
