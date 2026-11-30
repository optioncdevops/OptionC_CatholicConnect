import type { RouteObject } from 'react-router-dom'

/** The Event Settings screen (feature 4, menu path `/event-settings`); the event is chosen in the page or given as `?eventId=`. */
export const eventSettingRoutes: RouteObject[] = [
  { path: 'event-settings', lazy: async () => ({ Component: (await import('../pages/EventSettingPage')).default }) },
]
