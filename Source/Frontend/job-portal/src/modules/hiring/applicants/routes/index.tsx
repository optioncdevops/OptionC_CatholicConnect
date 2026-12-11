import type { RouteObject } from 'react-router-dom'

/** Applicants (menu Hiring > Applicants, posters only: the router puts them inside its poster guard): the list (`/applicants`) and the details (`/applicant-details`); the ids in `location.state`. */
export const applicantRoutes: RouteObject[] = [
  { path: 'applicants', lazy: async () => ({ Component: (await import('../pages/ApplicantListPage')).default }) },
  { path: 'applicant-details', lazy: async () => ({ Component: (await import('../pages/ApplicantDetailsPage')).default }) },
]
