import type { RouteObject } from 'react-router-dom'

/** The Role Rights screen (feature 43, menu path `/role-rights`). */
export const roleRightRoutes: RouteObject[] = [
  { path: 'role-rights', lazy: async () => ({ Component: (await import('../pages/RoleRightPage')).default }) },
]
