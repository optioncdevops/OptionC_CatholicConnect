/**
 * The signed-in user as the app shows it. The ids come from the API that issued the token; the browser never decides them. A parish-portal user also
 * carries the parish; a user of an organisation-scoped API (Donor) carries the organisation the token is scoped to.
 */
export interface SessionUser {
  id: string
  name: string
  email: string
  role: string
  roleId?: number
  dioceseId?: number
  dioceseName?: string
  parishId?: number
  parishName?: string
  organizationId?: number
  organizationName?: string
}

/** A role the signed-in user holds and can switch to. */
export interface SessionRole {
  roleId: number
  roleName: string
}

/** Kind of a menu entry: 0 section header, 1 top item (a link, or a group when it has no route), 2 child of a group. */
export type MenuEntryKind = 0 | 1 | 2

/** Access of the signed-in role to a menu entry: 1 Read/Write, 2 Read Only. Features the role may not use are not in the menu. */
export type MenuAccessRight = 1 | 2

/** One entry of the menu the API sends with the session (for example `Diocese.ModuleFeature` with the role's right). */
export interface MenuEntry {
  featureId: number
  parentId: number | null
  title: string
  kind: MenuEntryKind
  routePath: string | null
  icon: string | null
  sortOrder: number
  accessRight: MenuAccessRight
}

/** The answer of a sign-in or role switch API (`SignInResult`). */
export interface SignInAnswer {
  token: string
  expiresAt: string
  user: { userId: number; dioceseId?: number; dioceseName?: string; parishId?: number; parishName?: string; organizationId?: number; organizationName?: string; email: string; firstName: string; lastName: string; roleId: number; roleName: string }
  roles: SessionRole[]
  menu: MenuEntry[]
}
