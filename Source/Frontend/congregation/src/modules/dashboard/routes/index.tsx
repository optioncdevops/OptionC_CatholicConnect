import type { RouteObject } from 'react-router-dom'

/** The dashboard of the portal (the home page). */
export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
]
