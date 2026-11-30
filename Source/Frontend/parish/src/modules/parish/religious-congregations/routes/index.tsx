import type { RouteObject } from 'react-router-dom'

/** The Religious Congregations page (`/religious-congregations`, feature 113, RC12): read only, two tabs. */
export const religiousCongregationRoutes: RouteObject[] = [
  { path: 'religious-congregations', lazy: async () => ({ Component: (await import('../pages/ReligiousCongregationsPage')).default }) },
]
