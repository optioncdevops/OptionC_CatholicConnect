import type { RouteObject } from 'react-router-dom'

/** The donor screens (inside the layout): the Admin's list, add and edit forms (the id in `location.state`), Import Donors and rights, and the signed-in user's own profile. */
export const donorRoutes: RouteObject[] = [
  { path: 'donors', lazy: async () => ({ Component: (await import('../pages/DonorListPage')).default }) },
  { path: 'donors/add', lazy: async () => ({ Component: (await import('../pages/DonorFormPage')).default }) },
  { path: 'donors/edit', lazy: async () => ({ Component: (await import('../pages/DonorFormPage')).default }) },
  { path: 'donors/import', lazy: async () => ({ Component: (await import('../pages/DonorImportPage')).default }) },
  { path: 'donor-rights', lazy: async () => ({ Component: (await import('../pages/DonorRightsPage')).default }) },
  { path: 'profile', lazy: async () => ({ Component: (await import('../pages/ProfilePage')).default }) },
]
