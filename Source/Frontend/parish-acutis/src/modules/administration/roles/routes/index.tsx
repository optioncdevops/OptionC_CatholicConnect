import type { RouteObject } from 'react-router-dom'

/** The Role Details screen (menu "Role Details", feature 17). */
export const roleRoutes: RouteObject[] = [
  { path: 'role-details', lazy: async () => ({ Component: (await import('../pages/RoleListPage')).default }) },
]
