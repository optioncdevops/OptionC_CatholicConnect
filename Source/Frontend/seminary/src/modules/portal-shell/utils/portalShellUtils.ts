import { NAV_ACTIVE_FOR } from '@app/components/layout/nav'
import { findActiveNavPath } from '@app/components/layout/navActive'
import type { MenuEntry, SessionUser } from '@app/types/session'
import type { PendingPage, PortalSessionUser } from '../types/PortalShell.types'

/**
 * Menus of the Seminary Portal whose page has no Seminary API yet (module 10 and the seminarian's own pages): each route shows "Not Available Yet" instead
 * of data. Remove a path when its API and page are built.
 */
export const PENDING_PAGES: readonly PendingPage[] = [
  { path: 'reports', summary: 'The seminary reports, printed from the data of the portal.' },
  { path: 'audit-log', summary: 'Who changed what in the seminary, and when.' },
  { path: 'my-home', summary: 'The seminarian’s own home page.' },
  { path: 'my-formation', summary: 'The seminarian’s own formation stage and history.' },
  { path: 'my-evaluations', summary: 'The seminarian’s own evaluations and self-evaluations.' },
  { path: 'my-academics', summary: 'The seminarian’s own courses and grades.' },
]

/** True when the menu of the session opens `pathname` (its own entry, a page under it, or a page registered in `NAV_ACTIVE_FOR`). */
export function isPathAllowed(pathname: string, menu: readonly MenuEntry[]): boolean {
  const links = menu.flatMap((entry) => (entry.routePath ? [entry.routePath] : []))
  return findActiveNavPath(pathname, links, NAV_ACTIVE_FOR) !== undefined
}

/** The first page of the menu (the home of a seminarian, who has no Dashboard). */
export const firstPageOf = (menu: readonly MenuEntry[]): string =>
  [...menu].sort((a, b) => a.sortOrder - b.sortOrder).find((entry) => entry.routePath)?.routePath ?? '/'

/** The session user of the app from the Seminary API's user: the chosen seminary travels in `dioceseId` / `dioceseName`. */
export const toPortalSessionUser = (user: PortalSessionUser): SessionUser => ({
  id: String(user.userId),
  name: `${user.firstName} ${user.lastName}`.trim(),
  email: user.email,
  role: user.roleNames.join(', '),
  dioceseId: user.seminaryId > 0 ? user.seminaryId : undefined,
  dioceseName: user.seminaryId > 0 ? user.seminaryName : undefined,
})
