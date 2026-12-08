import type { RouteObject } from 'react-router-dom'

/** My Profile (menu Seeker > My Profile, Job Seekers only: the router puts it inside its seeker guard). */
export const profileRoutes: RouteObject[] = [
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
