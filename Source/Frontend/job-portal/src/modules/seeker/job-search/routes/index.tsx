import type { RouteObject } from 'react-router-dom'

/**
 * Find Jobs, Jobs For You, Job Alerts (JP6), Saved Jobs and Recently Viewed (menu Seeker), Add Job Alert and Edit Job Alert (JP6, the alert id of the edit in `location.state`), Alert Jobs (JP6, the alert id in `location.state`), the job page and the Employer page (Job Seekers only: the router puts them inside its seeker guard).
 * The job page carries the job id in the address (`/job?id=12`) so its link can be shared (PHASE.md D4-7); the Employer page takes its unit in `location.state`.
 */
export const jobSearchRoutes: RouteObject[] = [
  { path: 'jobs', lazy: async () => ({ Component: (await import('../pages/FindJobsPage')).default }) },
  { path: 'job', lazy: async () => ({ Component: (await import('../pages/JobPage')).default }) },
  { path: 'employer-details', lazy: async () => ({ Component: (await import('../pages/EmployerPage')).default }) },
  { path: 'jobs-for-you', lazy: async () => ({ Component: (await import('../pages/JobsForYouPage')).default }) },
  { path: 'job-alerts', lazy: async () => ({ Component: (await import('../pages/JobAlertListPage')).default }) },
  { path: 'add-job-alert', lazy: async () => ({ Component: (await import('../pages/JobAlertFormPage')).default }) },
  { path: 'edit-job-alert', lazy: async () => ({ Component: (await import('../pages/JobAlertFormPage')).default }) },
  { path: 'job-alert-jobs', lazy: async () => ({ Component: (await import('../pages/JobAlertJobsPage')).default }) },
  { path: 'saved-jobs', lazy: async () => ({ Component: (await import('../pages/SavedJobsPage')).default }) },
  { path: 'recently-viewed', lazy: async () => ({ Component: (await import('../pages/RecentlyViewedPage')).default }) },
]
