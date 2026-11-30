import { NAV_ACTIVE_FOR } from '@app/components/layout/nav'
import { findActiveNavPath } from '@app/components/layout/navActive'
import type { MenuEntry } from '@app/types/session'
import type { PendingPage } from '../types/PortalShell.types'

/** Menus whose screen is not built yet: each route shows "Coming In Phase N" until it is. Phases 1 to 11 are all built, so the list is empty. */
export const PENDING_PAGES: readonly PendingPage[] = []

/** Pages every signed-in person may open, whatever the menu: their own profile and the notifications. */
const ALWAYS_OPEN = ['/my-profile', '/notifications', '/notification-preferences', '/prototype-guide']

/** True when the menu of the session opens `pathname` (its own entry, a page under it, or a page registered in `NAV_ACTIVE_FOR`). */
export function isPathAllowed(pathname: string, menu: readonly MenuEntry[]): boolean {
  if (ALWAYS_OPEN.includes(pathname)) return true
  const links = menu.flatMap((entry) => (entry.routePath ? [entry.routePath] : []))
  return findActiveNavPath(pathname, links, NAV_ACTIVE_FOR) !== undefined
}

/** The first page of the menu (the home of a seminarian, who has no Dashboard). */
export const firstPageOf = (menu: readonly MenuEntry[]): string =>
  [...menu].sort((a, b) => a.sortOrder - b.sortOrder).find((entry) => entry.routePath)?.routePath ?? '/my-profile'
