import type { RouteObject } from 'react-router-dom'

/** The Prayer & Faith Life page of the members. */
export const prayerRoutes: RouteObject[] = [
  { path: 'prayer', lazy: async () => ({ Component: (await import('../pages/PrayerPage')).default }) },
]
