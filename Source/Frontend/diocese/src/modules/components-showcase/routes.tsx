import type { RouteObject } from 'react-router-dom'

export const showcaseRoutes: RouteObject[] = [
  { path: 'components', lazy: async () => ({ Component: (await import('./pages/ComponentsPage')).default }) },
]
