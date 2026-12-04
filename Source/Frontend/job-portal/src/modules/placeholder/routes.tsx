import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/** The menu entries of the Job Portal app whose screens are not built yet: each shows "Coming Soon" with its menu title. None for now (the job pages come with JP1). */
export const PENDING_PATHS: readonly string[] = []

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
