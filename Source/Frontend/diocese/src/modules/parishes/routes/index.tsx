import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/ParishFormPage')).default })

/**
 * The parish screens (legacy `/parish-details`, `/add-parish-details`, `/edit-parish-details/:id`, `/parish-profile/:id`; menu "Parish",
 * feature 10): the list, the profile, the add and edit form (the id travels in `location.state`) and the import page.
 */
export const parishRoutes: RouteObject[] = [
  { path: 'parishes', lazy: async () => ({ Component: (await import('../pages/ParishListPage')).default }) },
  { path: 'parish-profile', lazy: async () => ({ Component: (await import('../pages/ParishProfilePage')).default }) },
  { path: 'add-parish', lazy: form },
  { path: 'edit-parish', lazy: form },
  { path: 'import-parish', lazy: async () => ({ Component: (await import('../pages/ParishImportPage')).default }) },
]
