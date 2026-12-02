/**
 * The portal whose menu rights are edited: 1 Acutis (`ParishAcutis.ModuleRight`), 2 Diocese, 3 Parish. The Diocese and Parish portals are COMMON places (owner decision 2026-12-01): the rights
 * of a system role are set once here and apply to every diocese or parish, so no diocese or parish is chosen.
 */
export type UserRightPortalId = 1 | 2 | 3

/** The access of a role to a page: 0 Deny, 1 Read/Write, 2 Read Only. */
export type UserRightAccess = 0 | 1 | 2

/** Kind of a feature of the menu tree: 0 section header, 1 top-level item (a page, or a group when it has no route), 2 child of a group. */
export type UserRightFeatureKind = 0 | 1 | 2

/** A role of the Role select (`UserRight/GetRightRoles`). */
export interface RightRole {
  id: number
  name: string
}

/** The query of the roles: the portal (the Diocese and Parish portals list the system roles only). */
export interface RightRolesQuery {
  portalId: UserRightPortalId
}

/** The query of the feature tree: the portal and the role. */
export interface RightsQuery extends RightRolesQuery {
  roleId: number
}

/**
 * One feature of the portal menu with the role's effective access (`UserRight/GetRights`); `canGrant` false is a header or a group, which never takes a right of its own.
 * `accessRight` is null on the Diocese and Parish portals when the dioceses (or parishes) hold different values for the page: no radio is checked until one is chosen.
 */
export interface RightFeature {
  featureId: number
  parentId: number | null
  title: string
  kind: UserRightFeatureKind
  canGrant: boolean
  accessRight: UserRightAccess | null
}

/** The whole menu of a portal in menu order, with the access of the chosen role. */
export interface RightsTree {
  portalId: UserRightPortalId
  roleId: number
  roleName: string
  features: RightFeature[]
}

/** One right of the save body. */
export interface RightInput {
  featureId: number
  accessRight: UserRightAccess
}

/** The body of `UserRight/SaveRights`: the portal, the role and the rights that changed. The API takes the signed-in user from the token. */
export interface SaveRightsInput {
  portalId: UserRightPortalId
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
  /** True for the User Rights row that the API refuses to lower: the signed-in user's own role and the Acutis Admin role (Acutis portal), the Admin role (Parish portal). */
  locked: boolean
}

/** The values of the page form: the selections as the selects hold them (ids as text) and the grid rows. */
export interface UserRightFormValues {
  portalId: string
  roleId: string
  rights: UserRightRow[]
}
