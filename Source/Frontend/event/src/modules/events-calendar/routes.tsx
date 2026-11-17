import type { RouteObject } from 'react-router-dom'

export const eventsCalendarRoutes: RouteObject[] = [
  { path: 'events-calendar', lazy: async () => ({ Component: (await import('./pages/EventsCalendarPage')).default }) },
]
