import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Event portal whose screens are not built yet (.claude/phases/Event/PHASES.md; the paths are the `RoutePath`
 * values seeded by Source/Database/2.Script/078_Event_ModuleFeature.sql, 101 and 103, `/` being the dashboard): each shows "Coming Soon" with its
 * menu title, so no menu link leads to "Not Found". Remove a path here when its module is built.
 */
export const PENDING_PATHS = [
  'events-calendar', 'donations', 'in-kind-gifts',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
