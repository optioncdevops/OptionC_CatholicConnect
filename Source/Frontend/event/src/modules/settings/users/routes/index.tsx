import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/UserFormPage')).default })

/**
 * The Users screens (feature 41, menu path `/users`): the list, the add (`/add-user`) and the edit or view (`/edit-user`); the user id travels in the router state
 * (rule F-22).
 */
export const userRoutes: RouteObject[] = [
  { path: 'users', lazy: async () => ({ Component: (await import('../pages/UserListPage')).default }) },
  { path: 'add-user', lazy: formPage },
  { path: 'edit-user', lazy: formPage },
]
