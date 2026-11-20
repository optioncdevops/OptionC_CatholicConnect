import type { RouteObject } from 'react-router-dom'

/** Works: the schools, hospitals, retreat houses and other works of the congregation (Provincial only), add and edit in a dialog. */
export const workRoutes: RouteObject[] = [
  { path: 'works', lazy: async () => ({ Component: (await import('../pages/WorkListPage')).default }) },
]
