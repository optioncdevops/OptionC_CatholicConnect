import type { RouteObject } from 'react-router-dom'

/** Users (Provincial only): the portal users of the congregation; invite a Local Superior, edit, deactivate, reset the password. */
export const userRoutes: RouteObject[] = [
  { path: 'users', lazy: async () => ({ Component: (await import('../pages/UserListPage')).default }) },
]
