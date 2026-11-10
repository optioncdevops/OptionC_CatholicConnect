import type { RouteObject } from 'react-router-dom'

/** The profile of the signed-in user and the change password form. Not a menu entry: it opens from the dashboard. */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
