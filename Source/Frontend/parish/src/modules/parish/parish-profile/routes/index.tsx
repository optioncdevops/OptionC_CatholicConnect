import type { RouteObject } from 'react-router-dom'

/** The Parish page (`/parish`, feature 33) and its edit form (`/edit-parish`; the parish is the signed-in user's, so no id travels). */
export const parishProfileRoutes: RouteObject[] = [
  { path: 'parish', lazy: async () => ({ Component: (await import('../pages/ParishPage')).default }) },
  { path: 'edit-parish', lazy: async () => ({ Component: (await import('../pages/ParishFormPage')).default }) },
]
