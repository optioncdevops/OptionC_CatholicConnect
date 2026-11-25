/** A role whose page rights can be edited (`RoleRight/GetRoleRightRoles`). */
export interface RoleRightRole {
  roleId: number
  roleName: string
}

/** One page of the portal with the access of a role on it (`RoleRight/GetRoleRights`): 0 None, 1 Read/Write, 2 Read Only. */
export interface RoleRightRow {
  featureId: number
  title: string
  groupTitle: string
  routePath: string
  accessRight: number
}

/** One page right of the save body. */
export interface RoleRightItemInput {
  featureId: number
  accessRight: number
}

/** The body of the save (`RoleRight/UpdateRoleRights`): the role and the access to every page of the grid; the organisation is never sent. */
export interface RoleRightInput {
  roleId: number
  rights: RoleRightItemInput[]
}

/** The access a person has changed on screen: the page id and the chosen access as the text of the radio option ('0', '1' or '2'). */
export type RoleRightChanges = Readonly<Record<number, string>>
