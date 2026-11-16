import type { RouteObject } from 'react-router-dom'

/** The organisation view of a donor (inside the layout; the menu path `/organization`). */
export const membershipRoutes: RouteObject[] = [
  { path: 'organization', lazy: async () => ({ Component: (await import('../pages/OrganizationDetailsPage')).default }) },
]
