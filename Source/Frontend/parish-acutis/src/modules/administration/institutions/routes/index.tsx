import type { RouteObject } from 'react-router-dom'

/** The institution screens (menu "Institutions", feature 18, read only): the list of every diocese and the details page (the id in `location.state`). */
export const institutionRoutes: RouteObject[] = [
  { path: 'institutions', lazy: async () => ({ Component: (await import('../pages/InstitutionListPage')).default }) },
  { path: 'view-institution', lazy: async () => ({ Component: (await import('../pages/InstitutionViewPage')).default }) },
]
