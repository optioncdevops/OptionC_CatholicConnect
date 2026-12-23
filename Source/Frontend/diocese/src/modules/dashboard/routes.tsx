import type { RouteObject } from 'react-router-dom'

export const dashboardRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('./pages/DashboardPage')).default }) },
  // Prototype (sample data, no API): the Diocese Health Dashboard under its own menu entry until the backend is approved.
  { path: '/diocese-health-dashboard', lazy: async () => ({ Component: (await import('./pages/HealthDashboardPage')).default }) },
]
