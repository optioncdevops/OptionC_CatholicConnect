import type { RouteObject } from 'react-router-dom'

/** The Dashboard of the staff (`/`). A seminarian's My Home is in the my-portal module. */
export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
]
