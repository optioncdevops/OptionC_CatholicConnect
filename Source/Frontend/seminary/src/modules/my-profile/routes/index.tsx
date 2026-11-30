import type { RouteObject } from 'react-router-dom'

/** My Profile (the account menu's Profile entry), with Change Password. */
export const myProfileRoutes: RouteObject[] = [
  { path: 'my-profile', lazy: async () => ({ Component: (await import('../pages/MyProfilePage')).default }) },
]
