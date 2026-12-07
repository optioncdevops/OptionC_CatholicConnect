import type { RouteObject } from 'react-router-dom'

/** Dashboard: the index page of the portal (menu feature 1). */
export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
]
