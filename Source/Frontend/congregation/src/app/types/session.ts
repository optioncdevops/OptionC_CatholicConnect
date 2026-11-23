/**
 * The signed-in congregation user as the app shows it. The ids come from the token the Diocese API issued (`CongregationAuthentication/SignIn`,
 * scope rule RC17); the browser never decides them. `roleId` 1 Provincial, 2 Local Superior; a Local Superior also carries the house.
 */
export interface SessionUser {
  id: string
  name: string
  email: string
  role: string
  roleId?: number
  congregationId?: number
  congregationName?: string
  /** 1 Men, 2 Women. */
  congregationType?: number
  provinceId?: number | null
  provinceName?: string | null
  houseId?: number | null
  houseName?: string | null
}

/** A role the signed-in user holds and can switch to (the portal has none to switch to; kept for the shared layout). */
export interface SessionRole {
  roleId: number
  roleName: string
}

/** Kind of a menu entry: 0 section header, 1 top item (a link, or a group when it has no route), 2 child of a group. */
export type MenuEntryKind = 0 | 1 | 2

/** Access of the signed-in role to a menu entry: 1 Read/Write, 2 Read Only. Features the role may not use are not in the menu. */
export type MenuAccessRight = 1 | 2

/** One entry of the menu (the portal builds it from its static role menu, `nav.ts`). */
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

/** The portal roles of README 10.2. */
export const PORTAL_ROLE = Object.freeze({ provincial: 1, localSuperior: 2 } as const)

/** The answer of `CongregationAuthentication/SignIn` (README 10.2). */
export interface SignInAnswer {
  token: string
  /** When the token expires (UTC, ISO 8601; RC6 adds it to the 10.2 shape). The app signs out on the first 401 instead of reading it. */
  expiresAt: string
  user: {
    userId: number
    firstName: string
    lastName: string
    email: string
    role: number
    congregationId: number
    congregationName: string
    congregationType: number
    provinceId: number | null
    provinceName: string | null
    houseId: number | null
    houseName: string | null
  }
}
