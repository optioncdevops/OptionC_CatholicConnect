import type { RouteObject } from 'react-router-dom'

/** The Our Pastors page (`/our-pastors`, feature 101): the current pastor and clergy of the parish. */
export const ourPastorsRoutes: RouteObject[] = [
  { path: 'our-pastors', lazy: async () => ({ Component: (await import('../pages/OurPastorsPage')).default }) },
]
