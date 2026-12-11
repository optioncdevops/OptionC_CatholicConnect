import type { RouteObject } from 'react-router-dom'

/** Institution Profile (menu group Institution, feature 2): one page. */
export const institutionProfileRoutes: RouteObject[] = [
  { path: 'institution-profile', lazy: async () => ({ Component: (await import('../pages/InstitutionProfilePage')).default }) },
]
