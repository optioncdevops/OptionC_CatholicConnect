import type { RouteObject } from 'react-router-dom'

/** The Roles screen (feature 44, menu path `/roles`): one list; the add and the rename are a dialog on it (rule F-21: a short form). */
export const roleRoutes: RouteObject[] = [
  { path: 'roles', lazy: async () => ({ Component: (await import('../pages/RoleListPage')).default }) },
]
