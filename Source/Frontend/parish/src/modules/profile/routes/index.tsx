import type { RouteObject } from 'react-router-dom'

/** My Profile (legacy `user-profile` and the duplicate `change-password` page): the account, the contact details, the photo and the change password form. Not a sidebar entry: it opens from Profile in the header's account menu. */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
