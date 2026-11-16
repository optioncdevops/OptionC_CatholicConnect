import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Parish portal whose screens are not migrated yet (Doc/Migration/ParishPortal/MAPPING.md, phases 3 to 13; the
 * paths are the `RoutePath` values seeded by Source/Database/2.Script/054_Parish_ModuleFeature.sql): each shows "Coming Soon" with its
 * menu title, so no menu link leads to "Not Found". Remove a path here when its module is built. The dropped modules (Mass Requests,
 * Facility, Budget, the Mass Requests report; owner decisions P51 and P65) have no path: script 096 takes them out of the menu.
 */
export const PENDING_PATHS = [
  'alerts',
  'institutes',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
