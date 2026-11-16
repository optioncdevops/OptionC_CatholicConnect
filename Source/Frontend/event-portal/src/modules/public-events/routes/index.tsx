import type { RouteObject } from 'react-router-dom'

const landingPage = async () => ({ Component: (await import('../pages/EventLandingPage')).default })

/**
 * The public screens, open to anyone: Find Events (`/`), and the landing page of an event at `/registration?eventId=12` and, for a shared link,
 * at `/sharing?eventId=12` (the same page; the id on the query string is the legacy-compatible public link, the one exception to rule F-22).
 */
export const publicEventRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/FindEventsPage')).default }) },
  { path: 'registration', lazy: landingPage },
  { path: 'sharing', lazy: landingPage },
]
