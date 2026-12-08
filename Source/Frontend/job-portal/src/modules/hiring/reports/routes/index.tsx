import type { RouteObject } from 'react-router-dom'

/** Reports (menu Hiring > Reports, posters only: the router puts it inside its poster guard; PHASE.md JP9 D9-18): the Job, Applicant and Interview reports at `/reports`. */
export const reportRoutes: RouteObject[] = [
  { path: 'reports', lazy: async () => ({ Component: (await import('../pages/ReportsPage')).default }) },
]
