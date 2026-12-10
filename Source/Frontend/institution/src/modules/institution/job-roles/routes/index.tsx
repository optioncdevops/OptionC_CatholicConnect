import type { RouteObject } from 'react-router-dom'

/** Job Roles (menu group Institution, feature 5): the list with its add / edit dialog. */
export const jobRoleRoutes: RouteObject[] = [
  { path: 'job-roles', lazy: async () => ({ Component: (await import('../pages/JobRoleListPage')).default }) },
]
