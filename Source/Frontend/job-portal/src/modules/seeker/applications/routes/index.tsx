import type { RouteObject } from 'react-router-dom'

/** Apply, My Applications (menu Seeker > My Applications) and the application detail (Job Seekers only: the router puts them inside its seeker guard). */
export const applicationRoutes: RouteObject[] = [
  { path: 'apply-job', lazy: async () => ({ Component: (await import('../pages/ApplyPage')).default }) },
  { path: 'applications', lazy: async () => ({ Component: (await import('../pages/ApplicationListPage')).default }) },
  { path: 'application-details', lazy: async () => ({ Component: (await import('../pages/ApplicationDetailsPage')).default }) },
]
