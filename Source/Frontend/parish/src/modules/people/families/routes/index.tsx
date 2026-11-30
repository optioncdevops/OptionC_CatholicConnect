import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/FamilyFormPage')).default })

/**
 * The Families screens (feature 5): the list (`/families`), the add (`/add-family`), the edit (`/edit-family`, the id in `location.state`),
 * the transfers (`/family-history`, the id in `location.state`) and the bulk edit (`/bulk-edit-families`).
 */
export const familyRoutes: RouteObject[] = [
  { path: 'families', lazy: async () => ({ Component: (await import('../pages/FamilyListPage')).default }) },
  { path: 'add-family', lazy: formPage },
  { path: 'edit-family', lazy: formPage },
  { path: 'family-history', lazy: async () => ({ Component: (await import('../pages/FamilyHistoryPage')).default }) },
  { path: 'bulk-edit-families', lazy: async () => ({ Component: (await import('../pages/BulkEditFamiliesPage')).default }) },
]
