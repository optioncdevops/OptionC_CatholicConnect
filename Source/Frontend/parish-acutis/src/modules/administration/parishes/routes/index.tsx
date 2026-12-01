import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/ParishFormPage')).default })

/**
 * The parish screens (menu "Parish Details", feature 4): the list, the add and edit form (the edit id travels in `location.state`) and the
 * users of one parish (`/parish-users`, the parish id in `location.state`).
 */
export const parishRoutes: RouteObject[] = [
  { path: 'parish-details', lazy: async () => ({ Component: (await import('../pages/ParishListPage')).default }) },
  { path: 'add-parish-details', lazy: form },
  { path: 'edit-parish-details', lazy: form },
  { path: 'parish-users', lazy: async () => ({ Component: (await import('../pages/ParishUsersPage')).default }) },
]
