import type { RouteObject } from 'react-router-dom'

/** The Cluster Dashboard (menu feature 129, script 856): `/cluster-dashboard`, shown only while the user's own parish is in a cluster. */
export const clusterDashboardRoutes: RouteObject[] = [
  { path: 'cluster-dashboard', lazy: async () => ({ Component: (await import('../pages/ClusterDashboardPage')).default }) },
]
