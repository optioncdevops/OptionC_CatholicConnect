import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/AttendeeFormPage')).default })

/**
 * The Attendees screens (feature 28, menu path `/attendees`): the add
 * (`/add-attendee`) and the edit or view (`/edit-attendee`), and the three-step import (`/import-attendees`); the event and the attendee id
 * travel in the router state (rule F-22).
 */
export const attendeeRoutes: RouteObject[] = [
  { path: 'add-attendee', lazy: formPage },
  { path: 'edit-attendee', lazy: formPage },
  { path: 'import-attendees', lazy: async () => ({ Component: (await import('../pages/ImportAttendeesPage')).default }) },
]
