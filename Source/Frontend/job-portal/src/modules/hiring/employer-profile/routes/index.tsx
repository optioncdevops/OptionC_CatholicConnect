import type { RouteObject } from 'react-router-dom'

/** The Employer Profile screen (menu Hiring > Employer Profile, posters only: the router puts it inside its poster guard): `/employer-profile`. */
export const employerProfileRoutes: RouteObject[] = [
  { path: 'employer-profile', lazy: async () => ({ Component: (await import('../pages/EmployerProfilePage')).default }) },
]
