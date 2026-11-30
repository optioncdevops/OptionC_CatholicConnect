import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/PriestFormPage')).default })

/** The pastor screens (legacy `/priests`, `/add-priests[/:id]`; menu "Members" > "Pastors Details", feature 14): the list, and the add and edit form (the id in `location.state`). */
export const priestRoutes: RouteObject[] = [
  { path: 'priests', lazy: async () => ({ Component: (await import('../pages/PriestListPage')).default }) },
  { path: 'add-priest', lazy: form },
  { path: 'edit-priest', lazy: form },
]
