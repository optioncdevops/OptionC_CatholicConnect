import type { RouteObject } from 'react-router-dom'

/** My Profile (the account menu's "Profile", the legacy `event-change-password` page): the account and the change password form. Not a menu entry. */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
