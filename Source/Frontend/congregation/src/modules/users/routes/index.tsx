import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/UserFormPage')).default })

/**
 * Users (Provincial only): the portal users of the congregation; Invite Local Superior (`/add-user`), Edit Local Superior (`/edit-user`, the user id in
 * `location.state`), deactivate, reset the password.
 */
export const userRoutes: RouteObject[] = [
  { path: 'users', lazy: async () => ({ Component: (await import('../pages/UserListPage')).default }) },
  { path: 'add-user', lazy: form },
  { path: 'edit-user', lazy: form },
]
