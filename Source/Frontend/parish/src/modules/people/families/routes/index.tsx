import { Navigate, type RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/FamilyFormPage')).default })

/**
 * The Families screens (feature 5): the list (`/families`), the add (`/add-family`), the edit (`/edit-family`, the id in `location.state`),
 * the transfers and head changes (`/family-history`, the id in `location.state`), the bulk edit (`/bulk-edit-families`) and the Head Of Family Report
 * (`/family-head-report`, phase 16 step A). `/family-transfers` (feature 307, its own page until 2026-12-10) opens the Family Transfers tab of the list: the
 * saved notifications link to it.
 */
export const familyRoutes: RouteObject[] = [
  { path: 'families', lazy: async () => ({ Component: (await import('../pages/FamilyListPage')).default }) },
  { path: 'add-family', lazy: formPage },
  { path: 'edit-family', lazy: formPage },
  { path: 'family-history', lazy: async () => ({ Component: (await import('../pages/FamilyHistoryPage')).default }) },
  { path: 'bulk-edit-families', lazy: async () => ({ Component: (await import('../pages/BulkEditFamiliesPage')).default }) },
  { path: 'family-transfers', element: <Navigate to="/families" state={{ tab: 'transfers' }} replace /> },
  { path: 'family-head-report', lazy: async () => ({ Component: (await import('../reports/FamilyHeadReportPage')).default }) },
]
