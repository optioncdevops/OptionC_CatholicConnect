import type { RouteObject } from 'react-router-dom'

/** My Profile of the signed-in congregation user with the change password form (menu entry My Profile, and the account menu). */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
