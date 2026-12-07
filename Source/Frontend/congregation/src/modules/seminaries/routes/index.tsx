import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/SeminaryFormPage')).default })

/** The seminary screens (menu "Seminaries", Congregation feature 15, the Provincial only; URD 7.1): the list, and the add and edit form (the id in `location.state`). */
export const seminaryRoutes: RouteObject[] = [
  { path: 'seminaries', lazy: async () => ({ Component: (await import('../pages/SeminaryListPage')).default }) },
  { path: 'add-seminary', lazy: form },
  { path: 'edit-seminary', lazy: form },
]
