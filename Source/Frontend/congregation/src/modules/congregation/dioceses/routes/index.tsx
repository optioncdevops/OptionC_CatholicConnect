import type { RouteObject } from 'react-router-dom'

/** Dioceses (read only): the presences of the congregation within the province. */
export const dioceseRoutes: RouteObject[] = [
  { path: 'dioceses', lazy: async () => ({ Component: (await import('../pages/DioceseListPage')).default }) },
]
