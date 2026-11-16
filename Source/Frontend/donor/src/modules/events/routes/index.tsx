import type { RouteObject } from 'react-router-dom'

/** The event screens of an Admin (inside the layout): the list (menu path `/events`) and the add and edit forms (the id in `location.state`). */
export const eventRoutes: RouteObject[] = [
  { path: 'events', lazy: async () => ({ Component: (await import('../pages/EventListPage')).default }) },
  { path: 'events/add', lazy: async () => ({ Component: (await import('../pages/EventFormPage')).default }) },
  { path: 'events/edit', lazy: async () => ({ Component: (await import('../pages/EventFormPage')).default }) },
]
