import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The portal whose menu rights are edited: 1 Acutis (`ParishAcutis.ModuleRight`), 2 Diocese (`Diocese.ModuleRight`). The Parish portal is not available. */
export type UserRightPortalId = 1 | 2

/** The access of a role to a page: 0 Deny, 1 Read/Write, 2 Read Only. */
export type UserRightAccess = 0 | 1 | 2

/** Kind of a feature of the menu tree: 0 section header, 1 top-level item (a page, or a group when it has no route), 2 child of a group. */
export type UserRightFeatureKind = 0 | 1 | 2

/** A role of the Role select (`UserRight/GetRightRoles`). */
export interface RightRole {
  id: number
  name: string
}

/** A diocese of the Diocese select (`UserRight/GetRightDioceses`); `code` may be null. */
export interface RightDiocese {
  id: number
  code: string | null
  name: string
}

/** The query of the roles: the portal and, for the Diocese portal, the diocese. */
export interface RightRolesQuery {
  portalId: UserRightPortalId
  dioceseId?: number
}

/** The query of the diocese selector: the server page and the name prefix (the API ignores `sortBy` and `sortDescending`). */
export type RightDiocesesQuery = PageQuery

/** The query of the feature tree: the portal, the role and, for the Diocese portal, the diocese. */
export interface RightsQuery extends RightRolesQuery {
  roleId: number
}

/** One feature of the portal menu with the role's effective access (`UserRight/GetRights`); `canGrant` false is a header or a group, which never takes a right of its own. */
export interface RightFeature {
  featureId: number
  parentId: number | null
  title: string
  kind: UserRightFeatureKind
  canGrant: boolean
  accessRight: UserRightAccess
}

/** The whole menu of a portal in menu order, with the access of the chosen role. */
export interface RightsTree {
  portalId: UserRightPortalId
  roleId: number
  roleName: string
  dioceseId: number | null
  dioceseName: string | null
  features: RightFeature[]
}

/** One right of the save body. */
export interface RightInput {
  featureId: number
  accessRight: UserRightAccess
}

/** The body of `UserRight/SaveRights`: the scope and the rights that changed. The API takes the signed-in user from the token. */
export interface SaveRightsInput {
  portalId: UserRightPortalId
  roleId: number
  dioceseId?: number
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
  /** True for the User Rights row of the signed-in user's own role and of the Acutis Admin role (the API refuses to lower it). */
  locked: boolean
}

/** The values of the page form: the three selections as the selects hold them (ids as text) and the grid rows. */
export interface UserRightFormValues {
  portalId: string
  dioceseId: string
  roleId: string
  rights: UserRightRow[]
}
