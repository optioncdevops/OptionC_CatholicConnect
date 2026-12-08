import type { RouteObject } from 'react-router-dom'

/** The signed-in user's own account (menu header My Account): My Profile (also the account menu's Profile entry) and Change Password. */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
  { path: 'change-password', lazy: async () => ({ Component: (await import('../pages/ChangePasswordPage')).default }) },
]
