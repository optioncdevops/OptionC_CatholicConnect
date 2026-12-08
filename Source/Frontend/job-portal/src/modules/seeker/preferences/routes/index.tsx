import type { RouteObject } from 'react-router-dom'

/** Job Preferences (menu Seeker > Job Preferences, Job Seekers only: the router puts it inside its seeker guard). */
export const preferenceRoutes: RouteObject[] = [
  { path: 'preferences', lazy: async () => ({ Component: (await import('../pages/PreferencesPage')).default }) },
]
