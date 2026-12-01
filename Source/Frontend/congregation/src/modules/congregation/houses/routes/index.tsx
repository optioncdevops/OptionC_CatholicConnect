import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/HouseFormPage')).default })

/** Houses: the houses of the congregation (a Local Superior: the own house), Add House and Edit House (the house id in `location.state`). */
export const houseRoutes: RouteObject[] = [
  { path: 'houses', lazy: async () => ({ Component: (await import('../pages/HouseListPage')).default }) },
  { path: 'add-house', lazy: form },
  { path: 'edit-house', lazy: form },
]
