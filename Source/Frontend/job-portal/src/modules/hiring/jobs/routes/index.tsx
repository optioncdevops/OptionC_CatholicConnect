import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/JobFormPage')).default })

/**
 * The job screens (menu Hiring > My Jobs, posters only: the router puts them inside its poster guard): the list (`/my-jobs`), the form (`/add-job`,
 * `/edit-job`) and the details (`/job-details`); the id in `location.state`.
 */
export const jobRoutes: RouteObject[] = [
  { path: 'my-jobs', lazy: async () => ({ Component: (await import('../pages/JobListPage')).default }) },
  { path: 'add-job', lazy: formPage },
  { path: 'edit-job', lazy: formPage },
  { path: 'job-details', lazy: async () => ({ Component: (await import('../pages/JobDetailsPage')).default }) },
]
