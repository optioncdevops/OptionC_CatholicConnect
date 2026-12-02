import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * A role of the Acutis portal (`Role/GetRoleList`, `Role/GetRoleById`). `isSystem` is a seeded role: it cannot be renamed or deleted. `userCount` is how many
 * accounts have the role: a role with accounts cannot be deleted. The menu and access rights of a role are given on the User Rights page.
 */
export interface RoleRow {
  id: number
  name: string
  isSystem: boolean
  userCount: number
}

/** The query of the list: the server paging (`sortBy`: `name`, `type` or `users`) and the search. */
export type RoleQuery = PageQuery

/** The body of an add: the name. The API stamps the creator; nothing else is sent. */
export interface RoleInput {
  name: string
}

/** The body of an update: the name plus the id of the role. */
export interface RoleUpdateInput extends RoleInput {
  id: number
}

/** The values of the add and edit dialog: the name. */
export interface RoleFormValues {
  name: string
}
