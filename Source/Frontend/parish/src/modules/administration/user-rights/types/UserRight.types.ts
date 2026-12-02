/** The access of a role to a page: 0 Deny, 1 Read/Write, 2 Read Only. */
export type UserRightAccess = 0 | 1 | 2

/** Kind of a feature of the menu tree: 0 section header, 1 top-level item (a page, or a group when it has no route), 2 child of a group. */
export type UserRightFeatureKind = 0 | 1 | 2

/** A role of the Role select (`UserRight/GetRightRoles`): a global role or a role of the signed-in user's parish. */
export interface RightRole {
  id: number
  name: string
  /** True for a system role (added in the Acutis system for every parish): its rights are read only here. */
  isSystem: boolean
}

/** The query of the feature tree: the role (the parish is the signed-in user's, from the token). */
export interface RightsQuery {
  roleId: number
}

/**
 * One feature of the Parish menu with the role's effective access (`UserRight/GetRights`); `canGrant` false is a header or a group, which never
 * takes a right of its own; `isParishRight` says whether the access comes from a row of this parish or from the default of the role.
 */
export interface RightFeature {
  featureId: number
  parentId: number | null
  title: string
  kind: UserRightFeatureKind
  canGrant: boolean
  accessRight: UserRightAccess
  isParishRight: boolean
}

/** The whole Parish menu in menu order, with the access of the chosen role in the signed-in user's parish. */
export interface RightsTree {
  roleId: number
  roleName: string
  isSystem: boolean
  features: RightFeature[]
}

/** One right of the save body. */
export interface RightInput {
  featureId: number
  accessRight: UserRightAccess
}

/** The body of `UserRight/SaveRights`: the role and the rights that changed. The API takes the parish and the signed-in user from the token. */
export interface SaveRightsInput {
  roleId: number
  rights: RightInput[]
}

/**
 * A row of the rights grid: one feature of the tree with its place (`category`, `mainMenu`, `subMenu`), its access and the access as stored.
 * A group row (`canGrant` false with children) shows the common access of its children, or none, and is only a shortcut that sets them all.
 */
export interface UserRightRow {
  featureId: number
  parentId: number | null
  title: string
  kind: UserRightFeatureKind
  canGrant: boolean
  hasChildren: boolean
  category: string
  mainMenu: string
  subMenu: string
  /** The access shown and sent; null for a header, or for a group whose children differ. */
  accessRight: UserRightAccess | null
  /** The access as the API last sent it (null for a row that takes no right); a page row whose `accessRight` differs is a change. */
  savedAccessRight: UserRightAccess | null
  /** True when the stored access is the default of the role, not a row of this parish. */
  isDefault: boolean
  /** True for the User Rights row of a role the signed-in user holds and of the Admin role (the API refuses to lower it). */
  locked: boolean
}

/** The values of the page form: the role as the select holds it (id as text) and the grid rows. */
export interface UserRightFormValues {
  roleId: string
  rights: UserRightRow[]
}
