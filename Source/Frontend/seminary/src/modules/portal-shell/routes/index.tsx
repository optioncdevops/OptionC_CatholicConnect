import type { RouteObject } from 'react-router-dom'
import { PENDING_PAGES } from '../utils/portalShellUtils'

const comingSoon = async () => ({ Component: (await import('../pages/ComingSoonPage')).default })

/** The menus a later phase of the prototype builds: each shows "Coming In Phase N", so every menu link opens a page now. Remove a path when its phase is built. */
export const portalShellRoutes: RouteObject[] = PENDING_PAGES.map((page) => ({ path: page.path, lazy: comingSoon }))
