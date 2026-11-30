import type { RouteObject } from 'react-router-dom'

/** The Organization Profile screen (feature 26, menu path `/organization-profile`). */
export const organizationProfileRoutes: RouteObject[] = [
  { path: 'organization-profile', lazy: async () => ({ Component: (await import('../pages/OrganizationProfilePage')).default }) },
]
