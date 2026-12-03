import type { RouteObject } from 'react-router-dom'
import { PENDING_PAGES } from '../utils/portalShellUtils'

const comingSoon = async () => ({ Component: (await import('../pages/ComingSoonPage')).default })

/** The menus whose Seminary API is not built yet: each shows "Not Available Yet", so every menu link opens a page. Remove a path when its page is built. */
export const portalShellRoutes: RouteObject[] = PENDING_PAGES.map((page) => (page.path === '' ? { index: true, lazy: comingSoon } : { path: page.path, lazy: comingSoon }))
