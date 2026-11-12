import type { RouteObject } from 'react-router-dom'

/** The Diocese (`/diocese`, feature 31) and Vicariate (`/vicariate`, feature 32) read-only pages of the Parish Profile menu. */
export const churchProfileRoutes: RouteObject[] = [
  { path: 'diocese', lazy: async () => ({ Component: (await import('../pages/DiocesePage')).default }) },
  { path: 'vicariate', lazy: async () => ({ Component: (await import('../pages/VicariatePage')).default }) },
]
