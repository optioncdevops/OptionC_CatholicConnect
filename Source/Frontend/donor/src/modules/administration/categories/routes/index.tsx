import type { RouteObject } from 'react-router-dom'

/** The category page of an Admin (inside the layout; the menu path of "Charitable Organization Donation"). */
export const categoryRoutes: RouteObject[] = [
  { path: 'charitable-organization-donation', lazy: async () => ({ Component: (await import('../pages/CategoryListPage')).default }) },
]
