import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/UserFormPage')).default })

/** The user screens (menu "User Details", feature 5): the list, the add form and the edit form (the id travels in `location.state`, rule F-22). */
export const userRoutes: RouteObject[] = [
  { path: 'user-details', lazy: async () => ({ Component: (await import('../pages/UserListPage')).default }) },
  { path: 'add-user-details', lazy: form },
  { path: 'edit-user-details', lazy: form },
]
