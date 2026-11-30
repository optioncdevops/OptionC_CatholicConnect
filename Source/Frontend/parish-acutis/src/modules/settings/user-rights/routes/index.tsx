import type { RouteObject } from 'react-router-dom'

/** The User Rights screen (legacy `/user-rights`; menu "User Rights", feature 7): one page, the portal, diocese and role selectors with the rights grid. */
export const userRightRoutes: RouteObject[] = [
  { path: 'user-rights', lazy: async () => ({ Component: (await import('../pages/UserRightPage')).default }) },
]
