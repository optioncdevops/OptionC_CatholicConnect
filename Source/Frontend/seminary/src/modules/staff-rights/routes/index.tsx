import type { RouteObject } from 'react-router-dom'

/** Administration > Staff Rights (User Rights only; the staff list is the Staff tab of User Details). */
export const staffRightsRoutes: RouteObject[] = [
  { path: 'staff-rights', lazy: async () => ({ Component: (await import('../pages/StaffRightsPage')).default }) },
]
