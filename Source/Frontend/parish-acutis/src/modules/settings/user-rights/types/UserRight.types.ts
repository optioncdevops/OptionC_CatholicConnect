import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The portal whose menu rights are edited: 1 Acutis (`ParishAcutis.ModuleRight`), 2 Diocese (`Diocese.ModuleRight`), 3 Parish (`Parish.ModuleRight`, rights per parish and role). */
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

/** A diocese of the Diocese select (`UserRight/GetRightDioceses`); `code` may be null. */
export interface RightDiocese {
  id: number
  code: string | null
  name: string
}

/** A parish of the Parish select (`UserRight/GetRightParishes`): the name, its code and the diocese it belongs to. */
export interface RightParish {
  id: number
  code: string | null
  name: string
  dioceseName: string | null
}

/**
 * The query of the roles: the portal and, for the Diocese portal, the diocese, for the Parish portal, the parish; or `applyToAll` for every diocese (Diocese portal) or
 * every parish (Parish portal), when only the global roles are listed.
 */
export interface RightRolesQuery {
  portalId: UserRightPortalId
  dioceseId?: number
  parishId?: number
  applyToAll?: boolean
}

/** The query of the diocese selector: the server page and the name prefix (the API ignores `sortBy` and `sortDescending`). */
export type RightDiocesesQuery = PageQuery

/** The query of the parish selector: the server page and the name or code prefix (the API ignores `sortBy` and `sortDescending`). */
export type RightParishesQuery = PageQuery

/** The query of the feature tree: the portal, the role and, for the Diocese portal, the diocese, for the Parish portal, the parish. */
export interface RightsQuery extends RightRolesQuery {
  roleId: number
}

/**
 * One feature of the portal menu with the role's effective access (`UserRight/GetRights`); `canGrant` false is a header or a group, which never takes a right of its own.
 * For all dioceses or all parishes `accessRight` is the access they share, or null when they differ.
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
  dioceseId: number | null
  dioceseName: string | null
  parishId: number | null
  parishName: string | null
  /** True for the rights of every diocese or every parish (then `dioceseId` and `parishId` are null). */
  applyToAll: boolean
  features: RightFeature[]
}

/** One right of the save body. */
export interface RightInput {
  featureId: number
  accessRight: UserRightAccess
}

/**
 * The body of `UserRight/SaveRights`: the scope and the rights that changed. With `applyToAll` the rights are saved for every diocese (and a new diocese) or as the default
 * of every parish (replacing each parish's own value of those pages). The API takes the signed-in user from the token.
 */
export interface SaveRightsInput {
  portalId: UserRightPortalId
  roleId: number
  dioceseId?: number
  parishId?: number
  applyToAll?: boolean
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

/** The values of the page form: the selections as the selects hold them (ids as text, or `USER_RIGHT_ALL_SCOPE` for all dioceses or all parishes) and the grid rows. */
export interface UserRightFormValues {
  portalId: string
  dioceseId: string
  parishId: string
  roleId: string
  rights: UserRightRow[]
}
