import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('./pages/ParishFormPage')).default })

/**
 * The parish screens (legacy `/parish-details`, `/add-parish-details`, `/edit-parish-details/:id`, `/parish-profile/:id`; menu "Parish",
 * feature 10).
 */
export const parishRoutes: RouteObject[] = [
  { path: 'parishes', lazy: async () => ({ Component: (await import('./pages/ParishListPage')).default }) },
  { path: 'parishes/new', lazy: form },
  { path: 'parishes/:id', lazy: async () => ({ Component: (await import('./pages/ParishProfilePage')).default }) },
  { path: 'parishes/:id/edit', lazy: form },
]
