import type { RouteObject } from 'react-router-dom'

/** Houses: the houses of the congregation (a Local Superior: the own house), add and edit in a dialog. */
export const houseRoutes: RouteObject[] = [
  { path: 'houses', lazy: async () => ({ Component: (await import('../pages/HouseListPage')).default }) },
]
