import type { RouteObject } from 'react-router-dom'

/** My Profile (legacy `user-profile` and the duplicate `change-password` page): the account, the contact details, the photo and the change password form. Not a menu entry: it opens from the account menu of the header (`appConfig.profilePath`). */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
