import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/EventFormPage')).default })

/**
 * The Events screens (feature 3, menu path `/events`): the list (`/events`), the add (`/events/new`), the read-only view (`/events/:id`) and the
 * edit (`/events/:id/edit`). The event id is a path parameter, as the design of phase 2 asks (deviation from the two-segment rule F-22).
 */
export const eventRoutes: RouteObject[] = [
  { path: 'events', lazy: async () => ({ Component: (await import('../pages/EventListPage')).default }) },
  { path: 'events/new', lazy: formPage },
  { path: 'events/:id', lazy: async () => ({ Component: (await import('../pages/EventViewPage')).default }) },
  { path: 'events/:id/edit', lazy: formPage },
  // A bookmarkable tab address (`/events/:id/checklist`) is sent to the tab page with `?eventId=:id`.
  { path: 'events/:id/:tab', lazy: async () => ({ Component: (await import('../pages/EventTabRedirectPage')).default }) },
]
