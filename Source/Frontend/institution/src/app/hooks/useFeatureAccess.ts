import { useSession } from '@app/stores/sessionStore'
import type { MenuEntry } from '@app/types/session'

/** What the signed-in role may do on a page. */
export interface FeatureAccess {
  canRead: boolean
  canWrite: boolean
}

/**
 * The access of a role to the page at `routePath`, from the menu the API sent with the session: Read/Write (1) can change, Read Only (2)
 * can only read, a page outside the menu cannot be used. An empty menu (prototype mode, or an API that sends no menu) gives full access.
 * This only hides controls: the API checks every right again on the server.
 */
export function featureAccess(menu: MenuEntry[], routePath: string): FeatureAccess {
  if (menu.length === 0) return { canRead: true, canWrite: true }
  const entry = menu.find((item) => item.routePath === routePath)
  return { canRead: entry !== undefined, canWrite: entry?.accessRight === 1 }
}

/** The access of the signed-in role to the page at `routePath` (see `featureAccess`). */
export function useFeatureAccess(routePath: string): FeatureAccess {
  const menu = useSession((state) => state.menu)
  return featureAccess(menu, routePath)
}
