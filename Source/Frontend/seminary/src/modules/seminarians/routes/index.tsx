import type { RouteObject } from 'react-router-dom'

/** Seminarians: the list and the profile (the id in `location.state`). */
export const seminariansRoutes: RouteObject[] = [
  { path: 'seminarians', lazy: async () => ({ Component: (await import('../pages/SeminariansListPage')).default }) },
  { path: 'seminarian-profile', lazy: async () => ({ Component: (await import('../pages/SeminarianProfilePage')).default }) },
]
