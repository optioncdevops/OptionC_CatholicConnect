import type { RouteObject } from 'react-router-dom'

/** The Check-In screen (feature 29, menu path `/check-in`): the scan box and the attendee list of one event (`/check-in?eventId=12`, or the event picker). */
export const checkInRoutes: RouteObject[] = [
  { path: 'check-in', lazy: async () => ({ Component: (await import('../pages/CheckInListPage')).default }) },
]
