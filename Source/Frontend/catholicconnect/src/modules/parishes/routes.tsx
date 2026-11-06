import type { RouteObject } from 'react-router-dom'

export const parishRoutes: RouteObject[] = [
  { path: 'parishes', lazy: async () => ({ Component: (await import('./pages/ParishListPage')).default }) },
  { path: 'parishes/new', lazy: async () => ({ Component: (await import('./pages/ParishFormPage')).default }) },
  { path: 'parishes/:id', lazy: async () => ({ Component: (await import('./pages/ParishDetailPage')).default }) },
  { path: 'parishes/:id/edit', lazy: async () => ({ Component: (await import('./pages/ParishFormPage')).default }) },
]
