import type { RouteObject } from 'react-router-dom'

/** The dashboard at `/` and at `/dashboard`, the path of the Home entry the database menu seeds for every role (`003_Donor_Menu.sql`). */
export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
  { path: 'dashboard', lazy: async () => ({ Component: (await import('../pages/DashboardPage')).default }) },
]
