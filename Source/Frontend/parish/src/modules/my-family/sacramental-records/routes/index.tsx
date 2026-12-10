import type { RouteObject } from 'react-router-dom'

/** The Sacramental Records of the Member Portal (`/sacramental-records`, menu "My Family", feature 302): the member's own entries, or the family's for its head. */
export const sacramentalRecordRoutes: RouteObject[] = [
  { path: 'sacramental-records', lazy: async () => ({ Component: (await import('../pages/SacramentalRecordsPage')).default }) },
]
