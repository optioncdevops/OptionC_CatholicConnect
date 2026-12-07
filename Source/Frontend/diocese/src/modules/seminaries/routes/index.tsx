import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/SeminaryFormPage')).default })

/** The seminary screens (menu "Seminaries", Diocese feature 74; URD 7.1): the list, and the add and edit form (the id in `location.state`). */
export const seminaryRoutes: RouteObject[] = [
  { path: 'seminaries', lazy: async () => ({ Component: (await import('../pages/SeminaryListPage')).default }) },
  { path: 'add-seminary', lazy: form },
  { path: 'edit-seminary', lazy: form },
]
