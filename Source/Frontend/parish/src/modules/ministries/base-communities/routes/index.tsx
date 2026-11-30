import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/BaseCommunityFormPage')).default })

/**
 * The Base Community screens (feature 44): the list (`/base-communities`), the add (`/add-base-community`) and the edit (`/edit-base-community`, the id in
 * `location.state`).
 */
export const baseCommunityRoutes: RouteObject[] = [
  { path: 'base-communities', lazy: async () => ({ Component: (await import('../pages/BaseCommunityListPage')).default }) },
  { path: 'add-base-community', lazy: formPage },
  { path: 'edit-base-community', lazy: formPage },
]
