import type { RouteObject } from 'react-router-dom'

/** My Parish Profile of the Member Portal (`/my-parish-profile`, menu "My Family", feature 310): the signed-in member's parish, read only. */
export const myParishProfileRoutes: RouteObject[] = [
  { path: 'my-parish-profile', lazy: async () => ({ Component: (await import('../pages/MyParishProfilePage')).default }) },
]
