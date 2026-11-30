import type { RouteObject } from 'react-router-dom'

/** Administration > Staff And Rights (tabs Staff and User Rights). */
export const staffRightsRoutes: RouteObject[] = [
  { path: 'staff-rights', lazy: async () => ({ Component: (await import('../pages/StaffRightsPage')).default }) },
]
