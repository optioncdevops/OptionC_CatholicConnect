import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/DioceseFormPage')).default })

/** The diocese screens (menu "Diocese Details", feature 3): the list, the add and edit form (the id in `location.state`) and the users of one diocese (the id in `location.state`). */
export const dioceseRoutes: RouteObject[] = [
  { path: 'diocese-details', lazy: async () => ({ Component: (await import('../pages/DioceseListPage')).default }) },
  { path: 'add-diocese-details', lazy: form },
  { path: 'edit-diocese-details', lazy: form },
  { path: 'diocese-users', lazy: async () => ({ Component: (await import('../pages/DioceseUsersPage')).default }) },
  { path: 'diocese-report', lazy: async () => ({ Component: (await import('../reports/DioceseReportPage')).default }) },
]
