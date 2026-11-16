import type { RouteObject } from 'react-router-dom'

/** The Liturgy Calendar screen (menu feature 58), read only. */
export const liturgyCalendarRoutes: RouteObject[] = [
  { path: 'liturgy-calendar', lazy: async () => ({ Component: (await import('../pages/LiturgyCalendarPage')).default }) },
]