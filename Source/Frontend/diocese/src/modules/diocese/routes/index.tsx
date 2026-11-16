import type { RouteObject } from 'react-router-dom'

/** The diocese details screen (legacy `/diocese-details`, menu "Diocese", feature 8): one edit page, the diocese is the signed-in user's own. */
export const dioceseRoutes: RouteObject[] = [
  { path: 'diocese', lazy: async () => ({ Component: (await import('../pages/DioceseFormPage')).default }) },
]
