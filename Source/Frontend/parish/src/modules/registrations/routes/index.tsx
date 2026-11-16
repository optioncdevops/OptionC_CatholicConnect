import type { RouteObject } from 'react-router-dom'

/**
 * The Registrations screen (feature 3): the list (`/registrations`) with the Sacramental Requests and their decisions, and the request form
 * (`/sacrament-request`) the register lists open, with the entry in `location.state`, and the requester's own requests (`/my-requests`, decision P60).
 */
export const registrationRoutes: RouteObject[] = [
  { path: 'registrations', lazy: async () => ({ Component: (await import('../pages/RegistrationListPage')).default }) },
  { path: 'sacrament-request', lazy: async () => ({ Component: (await import('../pages/SacramentRequestFormPage')).default }) },
  { path: 'my-requests', lazy: async () => ({ Component: (await import('../pages/MySacramentRequestsPage')).default }) },
]
