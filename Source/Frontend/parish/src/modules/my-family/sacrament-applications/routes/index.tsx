import type { RouteObject } from 'react-router-dom'

/** The Sacrament Applications of the Member Portal (`/sacrament-applications`, menu "My Family", feature 312, script 877). */
export const sacramentApplicationRoutes: RouteObject[] = [
  { path: 'sacrament-applications', lazy: async () => ({ Component: (await import('../pages/SacramentApplicationsPage')).default }) },
]
