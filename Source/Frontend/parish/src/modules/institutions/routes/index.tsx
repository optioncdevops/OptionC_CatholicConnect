import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/InstitutionFormPage')).default })

/** The Institutions screens (feature 100): the list (`/institutions`), the add (`/add-institution`) and the edit (`/edit-institution`, the id in `location.state`). */
export const institutionRoutes: RouteObject[] = [
  { path: 'institutions', lazy: async () => ({ Component: (await import('../pages/InstitutionListPage')).default }) },
  { path: 'add-institution', lazy: formPage },
  { path: 'edit-institution', lazy: formPage },
]
