import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/AttendeeFormPage')).default })

/**
 * The Attendees screens (feature 28, menu path `/attendees`): the list of one event (`/attendees?eventId=12`, or the event picker), the add
 * (`/add-attendee`) and the edit or view (`/edit-attendee`), and the three-step import (`/import-attendees`); the event and the attendee id
 * travel in the router state (rule F-22).
 */
export const attendeeRoutes: RouteObject[] = [
  { path: 'attendees', lazy: async () => ({ Component: (await import('../pages/AttendeeListPage')).default }) },
  { path: 'add-attendee', lazy: formPage },
  { path: 'edit-attendee', lazy: formPage },
  { path: 'import-attendees', lazy: async () => ({ Component: (await import('../pages/ImportAttendeesPage')).default }) },
]
