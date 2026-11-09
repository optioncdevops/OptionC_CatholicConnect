import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Diocese portal whose screens are not migrated yet (Doc/Migration/DiocesePortal/MAPPING.md, phases 2 to 6):
 * each shows "Coming Soon" with its menu title, so no menu link leads to "Not Found". Remove a path here when its module is built.
 */
export const PENDING_PATHS = [
  'user-rights', 'diocese-calendar', 'announcements', 'bishop-message', 'institutes', 'priests', 'religious-men',
  'religious-women', 'seminarians', 'staff', 'pastor-transfer', 'councils', 'commissions', 'associations', 'communities', 'ministry-groups',
  'programs', 'reports/baptism', 'reports/eucharist', 'reports/confirmation', 'reports/matrimony', 'reports/anointing', 'reports/funerals',
  'reports/custom', 'reports/directory', 'reports/institutes', 'reports/pastor-transfer', 'settings', 'data-acquisition',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
