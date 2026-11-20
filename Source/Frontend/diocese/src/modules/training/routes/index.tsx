import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/TrainingEventFormPage')).default })

/**
 * The Training pages (menu feature 55), served by the legacy school system through the Diocese API's forwarder: the Training page (tabs
 * Training Events and PD Certification Periods), the add and edit event form (the id in `location.state`), the registrations of an event
 * (the event id in `location.state`) and the attendance of a session (the session and event ids in `location.state`).
 */
export const trainingRoutes: RouteObject[] = [
  { path: 'training', lazy: async () => ({ Component: (await import('../pages/TrainingListPage')).default }) },
  { path: 'add-training-event', lazy: form },
  { path: 'edit-training-event', lazy: form },
  { path: 'training-registrations', lazy: async () => ({ Component: (await import('../pages/TrainingRegistrationsPage')).default }) },
  { path: 'training-attendance', lazy: async () => ({ Component: (await import('../pages/TrainingAttendancePage')).default }) },
]
