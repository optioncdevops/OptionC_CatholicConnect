import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/InstituteFormPage')).default })

/** The institute screens (legacy `/institute` with its add and edit modal; menu "Institutes", feature 12): the list, and the add and edit form (the id in `location.state`). */
export const instituteRoutes: RouteObject[] = [
  { path: 'institutes', lazy: async () => ({ Component: (await import('../pages/InstituteListPage')).default }) },
  { path: 'add-institute', lazy: form },
  { path: 'edit-institute', lazy: form },
]
