import type { RouteObject } from 'react-router-dom'

/** The dashboard (menu feature 1), the index route of the app. */
export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
]
