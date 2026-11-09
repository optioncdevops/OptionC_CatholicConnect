import type { RouteObject } from 'react-router-dom'

/** The diocese details screen (legacy `/diocese-details`, menu "Diocese", feature 8). */
export const dioceseRoutes: RouteObject[] = [
  { path: 'diocese', lazy: async () => ({ Component: (await import('./pages/DioceseDetailsPage')).default }) },
]
