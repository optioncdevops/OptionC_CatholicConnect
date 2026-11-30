import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/MassRequestFormPage')).default })

/**
 * Mass Requests (feature 62, script 148): the list (`/mass-requests`), the add (`/add-mass-request`) and the edit (`/edit-mass-request`, the id in
 * `location.state`). The Mass Request report (feature 75, `/mass-request-report`) is a page of the reports module, which owns the print page.
 */
export const massRequestRoutes: RouteObject[] = [
  { path: 'mass-requests', lazy: async () => ({ Component: (await import('../pages/MassRequestListPage')).default }) },
  { path: 'add-mass-request', lazy: formPage },
  { path: 'edit-mass-request', lazy: formPage },
]
