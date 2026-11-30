import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/SchoolGroupFormPage')).default })

/** The School Group pages (menu "Administration" > "School Group List", feature 53): the list, and the add and edit form (the id in `location.state`). */
export const schoolGroupRoutes: RouteObject[] = [
  { path: 'school-groups', lazy: async () => ({ Component: (await import('../pages/SchoolGroupListPage')).default }) },
  { path: 'add-school-group', lazy: form },
  { path: 'edit-school-group', lazy: form },
]
