import type { RouteObject } from 'react-router-dom'

/** Administration > Seminary Profile (view, then Edit). */
export const seminaryProfileRoutes: RouteObject[] = [
  { path: 'seminary-profile', lazy: async () => ({ Component: (await import('../pages/SeminaryProfilePage')).default }) },
]
