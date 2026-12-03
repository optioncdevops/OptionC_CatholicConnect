import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/** The menu entries of the Job Portal app whose screens are not built yet: each shows "Coming Soon" with its menu title. Remove a path here when its module is built. */
export const PENDING_PATHS = [
  'jobs',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
