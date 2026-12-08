import type { RouteObject } from 'react-router-dom'

/** My Résumés (menu Seeker > My Résumés, Job Seekers only: the router puts it inside its seeker guard). */
export const resumeRoutes: RouteObject[] = [
  { path: 'resumes', lazy: async () => ({ Component: (await import('../pages/ResumeListPage')).default }) },
]
