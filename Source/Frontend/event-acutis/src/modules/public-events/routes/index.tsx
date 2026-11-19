import type { RouteObject } from 'react-router-dom'

const landingPage = async () => ({ Component: (await import('../pages/EventLandingPage')).default })

/**
 * The public screens, open to anyone: Find Events (`/`), and the landing page of an event at `/registration?eventId=12` and, for a shared link,
 * at `/sharing?eventId=12` (the same page; the id on the query string is the legacy-compatible public link, the one exception to rule F-22), and the Donate Now page of a
 * fund-raising event at `/donate?eventId=12` (a pledge; the same kind of public link).
 */
export const publicEventRoutes: RouteObject[] = [
  { index: true, lazy: async () => ({ Component: (await import('../pages/FindEventsPage')).default }) },
  { path: 'registration', lazy: landingPage },
  { path: 'sharing', lazy: landingPage },
  { path: 'donate', lazy: async () => ({ Component: (await import('../pages/DonatePledgePage')).default }) },
]
