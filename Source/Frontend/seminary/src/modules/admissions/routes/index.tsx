import type { RouteObject } from 'react-router-dom'
import { DOCUMENT_VIEW_ROUTE } from '@app/utilities/documentFile'

/**
 * One admission paper on the whole tab (`/document/{relativePath}`, the link handed over in `localStorage`): signed in, but outside the portal layout and the menu
 * guard, because the API checked the right before it made the link.
 */
export const documentViewRoute: RouteObject = { path: `${DOCUMENT_VIEW_ROUTE}/*`, lazy: async () => ({ Component: (await import('../pages/DocumentViewPage')).default }) }

/** Admissions: the list, Add Application (paper), Edit Application (same form) and Review Application (the ids in `location.state`). */
export const admissionsRoutes: RouteObject[] = [
  { path: 'admissions', lazy: async () => ({ Component: (await import('../pages/AdmissionsListPage')).default }) },
  { path: 'add-application', lazy: async () => ({ Component: (await import('../pages/ApplicationFormPage')).default }) },
  { path: 'edit-application', lazy: async () => ({ Component: (await import('../pages/ApplicationFormPage')).default }) },
  { path: 'review-application', lazy: async () => ({ Component: (await import('../pages/ReviewApplicationPage')).default }) },
]
