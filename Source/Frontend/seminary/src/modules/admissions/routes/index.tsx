import type { RouteObject } from 'react-router-dom'

/** Admissions: the list, Add Application (paper) and Review Application (the id in `location.state`). */
export const admissionsRoutes: RouteObject[] = [
  { path: 'admissions', lazy: async () => ({ Component: (await import('../pages/AdmissionsListPage')).default }) },
  { path: 'add-application', lazy: async () => ({ Component: (await import('../pages/ApplicationFormPage')).default }) },
  { path: 'review-application', lazy: async () => ({ Component: (await import('../pages/ReviewApplicationPage')).default }) },
]
