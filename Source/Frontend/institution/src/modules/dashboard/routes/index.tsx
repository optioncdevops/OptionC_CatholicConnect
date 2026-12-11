import type { RouteObject } from 'react-router-dom'

/** The dashboard of the Institution portal (menu entry Dashboard, `/`). */
export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
]
