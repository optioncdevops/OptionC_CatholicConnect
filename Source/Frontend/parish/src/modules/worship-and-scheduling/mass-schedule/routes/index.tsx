import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/MassScheduleFormPage')).default })

/**
 * The Mass Schedule screens (menu feature 57): the parish and its mission parishes (`/mass-schedule`), the read-only schedule of a church
 * (`/view-mass-schedule`), its management with the places (`/edit-mass-schedule`) and the schedule form (`/add-mass-schedule-entry`,
 * `/edit-mass-schedule-entry`); the church travels in `location.state`.
 */
export const massScheduleRoutes: RouteObject[] = [
  { path: 'mass-schedule', lazy: async () => ({ Component: (await import('../pages/MassChurchListPage')).default }) },
  { path: 'view-mass-schedule', lazy: async () => ({ Component: (await import('../pages/MassScheduleViewPage')).default }) },
  { path: 'edit-mass-schedule', lazy: async () => ({ Component: (await import('../pages/MassScheduleManagePage')).default }) },
  { path: 'add-mass-schedule-entry', lazy: formPage },
  { path: 'edit-mass-schedule-entry', lazy: formPage },
]