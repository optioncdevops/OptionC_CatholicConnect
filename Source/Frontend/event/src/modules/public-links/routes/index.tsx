import type { RouteObject } from 'react-router-dom'
import { PORTAL_LINK_PATHS } from '../utils/portalLinkUtils'

/** The public event links, outside the sign-in guard: each forwards to the same path of the participant portal. */
export const publicLinkRoutes: RouteObject[] = PORTAL_LINK_PATHS.map((path) => ({
  path: `/${path}`,
  lazy: async () => ({ Component: (await import('../pages/PortalRedirectPage')).default }),
}))
