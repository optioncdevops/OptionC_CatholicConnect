import type { RouteObject } from 'react-router-dom'

/** The Documents Center (`/documents`, menu "My Family", feature 321): the parish's published documents, read only for every role. */
export const documentsCenterRoutes: RouteObject[] = [
  { path: 'documents', lazy: async () => ({ Component: (await import('../pages/DocumentsCenterPage')).default }) },
]
