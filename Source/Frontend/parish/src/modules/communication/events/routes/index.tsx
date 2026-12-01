import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/EventFormPage')).default })

/** The Events screens (menu feature Events under Communication 17): the list and month views (`/events`), the form (`/add-event`, `/edit-event`) and the view (`/view-event`); the id in `location.state`. */
export const eventRoutes: RouteObject[] = [
  { path: 'events', lazy: async () => ({ Component: (await import('../pages/EventListPage')).default }) },
  { path: 'add-event', lazy: formPage },
  { path: 'edit-event', lazy: formPage },
  { path: 'view-event', lazy: async () => ({ Component: (await import('../pages/EventViewPage')).default }) },
]
