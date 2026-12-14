import type { RouteObject } from 'react-router-dom'

/** My Household of the Member Portal (`/my-household`, menu "My Family", feature 313, script 906; in the menu only for the Head of Household). */
export const myHouseholdRoutes: RouteObject[] = [
  { path: 'my-household', lazy: async () => ({ Component: (await import('../pages/MyHouseholdPage')).default }) },
]
