import type { RouteObject } from 'react-router-dom'

/** The User Rights screen (legacy `/user-rights`; menu "User Rights", feature 16): one page, the role selector with the rights grid. */
export const userRightRoutes: RouteObject[] = [
  { path: 'user-rights', lazy: async () => ({ Component: (await import('../pages/UserRightPage')).default }) },
]
