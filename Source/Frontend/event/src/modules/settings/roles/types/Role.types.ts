import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * One role of the organisation (`OrganizationRoleResult`). `isBuiltIn` marks the Event Manager role, which cannot be renamed or deleted; `userCount` is the number of staff
 * who hold it (a role with staff cannot be deleted).
 */
export interface OrganizationRole {
  roleId: number
  roleName: string
  isBuiltIn: boolean
  userCount: number
  createdDate: string
}

/** The query of the list: the page, sort (`roleName` (default), `userCount`, `createdDate`) and search. */
export type RoleQuery = PageQuery

/** The body of `Role/SaveRole` and `Role/UpdateRole`; the role id travels in the query string of an update. */
export interface RoleInput {
  roleName: string
}

/** The values of the role form. */
export interface RoleFormValues {
  roleName: string
}

/** The role being edited in the dialog: `null` for an add. */
export type RoleDialogTarget = OrganizationRole | null
