import type { RouteObject } from 'react-router-dom'

/** My Profile (legacy `user-profile`): the account, the contact details and the photo; Account & Security (opened from My Profile): the change password form (legacy `change-password`) and the privacy settings. Not sidebar entries: My Profile opens from Profile in the header's account menu. */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
  { path: 'account-security', lazy: async () => ({ Component: (await import('../pages/AccountSecurityPage')).default }) },
]
